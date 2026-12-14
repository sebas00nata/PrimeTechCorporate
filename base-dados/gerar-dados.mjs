// Gera base-dados/dados/horarios.sql a partir dos JSON da app (app/BussTrack/Resources/Raw).
// Os JSON continuam a ser a fonte dos horários até haver área de administração:
// corrige-se o JSON pelos PDFs da Ribatejana, corre-se este script e cola-se o SQL no Supabase.
//
//   node base-dados/gerar-dados.mjs
//
// A importação pode repetir-se: atualiza o que existe, nunca apaga viagens (as que deixam de
// estar nos JSON ficam inativas, porque os serviços dos condutores apontam para elas).
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { fileURLToPath, pathToFileURL } from 'node:url';

const ESTACAO_CP = 'Vila Franca de Xira (Estação CP)';
const SEM_ESTACAO = 'Vila Franca de Xira';

// A nota N é nossa (não vem no dicionário dos PDFs) e não aparece nos cartões.
const NOTA_N = { texto: 'Não se faz nos dias úteis de agosto', mostrar: false };

/** "09:15" → 555 */
const paraMinutos = hora => {
	const [h, m] = hora.split(':').map(Number);
	return h * 60 + m;
};

/** Ex.: codigoViagem('901', 'uteis', 0, 455, 2) → '901-U-0-0735-2' */
export function codigoViagem(linha, dias, sentido, partidaMin, n) {
	const hhmm = String(Math.floor(partidaMin / 60)).padStart(2, '0') + String(partidaMin % 60).padStart(2, '0');
	return `${linha}-${dias === 'fds' ? 'F' : 'U'}-${sentido}-${hhmm}-${n}`;
}

/** Os minutos de cada hora, sempre a subir (depois da meia-noite passa de 1440). */
function minutosDaViagem(horas) {
	let anterior = 0;
	return horas.map(h => {
		if (h === null) return null;
		let min = paraMinutos(h);
		while (min < anterior) min += 24 * 60;
		anterior = min;
		return min;
	});
}

export function construirDados(horarios, rotas, paragensOsm) {
	const notas = {};
	for (const [codigo, texto] of Object.entries(horarios.notes)) notas[codigo] = { texto, mostrar: true };
	notas.N ??= NOTA_N;

	const rotaDe = numero => {
		const rota = rotas.routes.find(r => r.number === numero);
		if (!rota) throw new Error(`A linha ${numero} não tem traçado em rotas_ribatejana.json.`);
		return rota;
	};

	// Paragens dos horários: nome e coordenadas dos traçados (iguais em todas as linhas).
	const paragensPorNome = new Map();
	for (const rota of rotas.routes)
		for (const p of rota.stops)
			if (!paragensPorNome.has(p.name))
				paragensPorNome.set(p.name, { nome: p.name, lat: p.latitude, lon: p.longitude, osm_id: null, rua: null, abrigo: null, banco: null });

	const linhas = [];
	const percurso = [];
	const viagens = [];
	const horas = [];
	const repetidos = new Map();

	horarios.lines.forEach((linha, ordemLinha) => {
		const rota = rotaDe(linha.number);
		linhas.push({ numero: linha.number, nome: linha.name, cor: rota.color, tracado: rota.path, ordem: (ordemLinha + 1) * 10 });

		const sentidosVistos = new Set();
		for (const tabela of linha.tables) {
			const sentido = tabela.stops[0] === rota.stops[0].name ? 0 : 1;

			if (!sentidosVistos.has(sentido)) {
				sentidosVistos.add(sentido);
				tabela.stops.forEach((nome, i) => percurso.push({ linha: linha.number, sentido, ordem: (i + 1) * 10, paragem: nome }));
			}

			for (const trip of tabela.trips) {
				if (trip.t.length !== tabela.stops.length)
					throw new Error(`Linha ${linha.number}: um autocarro tem ${trip.t.length} horas para ${tabela.stops.length} paragens.`);

				const codigos = trip.note ?? '';
				const minutos = minutosDaViagem(trip.t);
				const partida = minutos.find(m => m !== null);
				const chave = codigoViagem(linha.number, tabela.days, sentido, partida, 0);
				const n = (repetidos.get(chave) ?? 0) + 1;
				repetidos.set(chave, n);
				const codigo = codigoViagem(linha.number, tabela.days, sentido, partida, n);

				viagens.push({ codigo, linha: linha.number, sentido, dias: tabela.days, notas: codigos });

				let seq = 0;
				tabela.stops.forEach((nome, i) => {
					if (minutos[i] === null) return;
					// Nota X: em Vila Franca de Xira para, mas não na estação CP.
					const paragem = codigos.includes('X') && nome === ESTACAO_CP ? SEM_ESTACAO : nome;
					horas.push({ viagem: codigo, seq: ++seq, paragem, minutos: minutos[i] });
				});
			}
		}
	});

	for (const h of horas)
		if (!paragensPorNome.has(h.paragem)) throw new Error(`A paragem "${h.paragem}" não tem coordenadas nos traçados.`);

	const paragens = [
		...paragensPorNome.values(),
		...paragensOsm.stops.map(p => ({
			nome: p.name, lat: p.latitude, lon: p.longitude, osm_id: p.osmId,
			rua: p.street ?? null, abrigo: p.hasShelter ?? null, banco: p.hasBench ?? null,
		})),
	];

	return { notas, linhas, paragens, percurso, viagens, horas };
}

/** Texto SQL entre plicas, com as plicas de dentro duplicadas. */
export const sqlTexto = valor => valor === null || valor === undefined ? 'null' : `'${String(valor).replaceAll("'", "''")}'`;
const sqlValor = v => typeof v === 'number' || typeof v === 'boolean' ? String(v) : sqlTexto(v);
const tuplos = linhas => linhas.map(l => `  (${l.map(sqlValor).join(', ')})`).join(',\n');

export function paraSql(dados, fonte) {
	const partes = [];
	const s = texto => partes.push(texto);

	s('begin;');
	s('-- Gerado por base-dados/gerar-dados.mjs a partir dos JSON da app. Não editar à mão.');

	s('\n-- Notas (letras dos horários)');
	s(`insert into public.notas (codigo, texto, mostrar) values\n${tuplos(Object.entries(dados.notas).map(([c, n]) => [c, n.texto, n.mostrar]))}\n` +
		'on conflict (codigo) do update set texto = excluded.texto, mostrar = excluded.mostrar;');

	s('\n-- Linhas (o traçado vai como JSON [[lat, lon], …]; o trigger preenche tracado_geo)');
	s(`insert into public.linhas (numero, nome, cor, tracado, ordem) values\n${tuplos(dados.linhas.map(l => [l.numero, l.nome, l.cor, JSON.stringify(l.tracado), l.ordem]))}\n` +
		'on conflict (numero) do update set nome = excluded.nome, cor = excluded.cor, tracado = excluded.tracado, ordem = excluded.ordem;');

	s('\n-- Paragens dos horários (pelo nome) e do OpenStreetMap (pelo número OSM)');
	const dosHorarios = dados.paragens.filter(p => p.osm_id === null);
	const doOsm = dados.paragens.filter(p => p.osm_id !== null);
	s(`insert into public.paragens (nome, lat, lon) values\n${tuplos(dosHorarios.map(p => [p.nome, p.lat, p.lon]))}\n` +
		'on conflict (nome) where osm_id is null do update set lat = excluded.lat, lon = excluded.lon;');
	s(`insert into public.paragens (nome, lat, lon, osm_id, rua, abrigo, banco) values\n${tuplos(doOsm.map(p => [p.nome, p.lat, p.lon, p.osm_id, p.rua, p.abrigo, p.banco]))}\n` +
		'on conflict (osm_id) do update set nome = excluded.nome, lat = excluded.lat, lon = excluded.lon, rua = excluded.rua, abrigo = excluded.abrigo, banco = excluded.banco;');

	s('\n-- Percurso de cada linha (apaga-se e volta a pôr-se)');
	s('delete from public.percurso_paragens where linha_id in (select id from public.linhas where numero in (' + dados.linhas.map(l => sqlTexto(l.numero)).join(', ') + '));');
	s(`insert into public.percurso_paragens (linha_id, sentido, ordem, paragem_id)\nselect l.id, v.sentido, v.ordem, p.id from (values\n${tuplos(dados.percurso.map(p => [p.linha, p.sentido, p.ordem, p.paragem]))}\n) as v(linha, sentido, ordem, paragem)\n` +
		'join public.linhas l on l.numero = v.linha\njoin public.paragens p on p.nome = v.paragem and p.osm_id is null;');

	s('\n-- Viagens (nunca se apagam: as que saíram dos JSON ficam inativas)');
	s(`insert into public.viagens (codigo, linha_id, sentido, dias, notas, ativa)\nselect v.codigo, l.id, v.sentido, v.dias, v.notas, true from (values\n${tuplos(dados.viagens.map(v => [v.codigo, v.linha, v.sentido, v.dias, v.notas]))}\n) as v(codigo, linha, sentido, dias, notas)\n` +
		'join public.linhas l on l.numero = v.linha\non conflict (codigo) do update set linha_id = excluded.linha_id, sentido = excluded.sentido, dias = excluded.dias, notas = excluded.notas, ativa = true;');
	s('update public.viagens set ativa = false where codigo not in (' + dados.viagens.map(v => sqlTexto(v.codigo)).join(', ') + ');');

	s('\n-- Horas em cada paragem (minutos desde a meia-noite; passam de 1440 depois da meia-noite)');
	s('delete from public.horas where viagem_id in (select id from public.viagens where codigo in (' + dados.viagens.map(v => sqlTexto(v.codigo)).join(', ') + '));');
	s(`insert into public.horas (viagem_id, seq, paragem_id, minutos)\nselect vi.id, v.seq, p.id, v.minutos from (values\n${tuplos(dados.horas.map(h => [h.viagem, h.seq, h.paragem, h.minutos]))}\n) as v(codigo, seq, paragem, minutos)\n` +
		'join public.viagens vi on vi.codigo = v.codigo\njoin public.paragens p on p.nome = v.paragem and p.osm_id is null;');

	s('\n-- Versão dos horários (a app compara-a com a da sua cópia)');
	s(`update public.versao_horarios set versao = versao + 1, atualizado_em = now(), fonte = ${sqlTexto(fonte)};`);
	s('\ncommit;\n');
	return partes.join('\n');
}

// Correr diretamente: lê os JSON da app e escreve dados/horarios.sql.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
	const raw = new URL('../app/BussTrack/Resources/Raw/', import.meta.url);
	const ler = nome => JSON.parse(readFileSync(fileURLToPath(new URL(nome, raw)), 'utf8'));
	const horarios = ler('horarios_ribatejana.json');
	const dados = construirDados(horarios, ler('rotas_ribatejana.json'), ler('paragens_samora_correia.json'));
	const destino = new URL('./dados/', import.meta.url);
	mkdirSync(destino, { recursive: true });
	writeFileSync(new URL('horarios.sql', destino), paraSql(dados, horarios.source), 'utf8');
	console.log(`dados/horarios.sql: ${dados.linhas.length} linhas, ${dados.viagens.length} viagens, ${dados.horas.length} horas, ${dados.paragens.length} paragens.`);
}

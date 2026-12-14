// Testes do gerador dos dados: node --test base-dados/testes/gerar-dados.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { codigoViagem, construirDados, paraSql, sqlTexto } from '../gerar-dados.mjs';

const raw = new URL('../../app/BussTrack/Resources/Raw/', import.meta.url);
const ler = nome => JSON.parse(readFileSync(fileURLToPath(new URL(nome, raw)), 'utf8'));
const horarios = ler('horarios_ribatejana.json');
const rotas = ler('rotas_ribatejana.json');
const paragensOsm = ler('paragens_samora_correia.json');
const dados = construirDados(horarios, rotas, paragensOsm);

const tabelas = horarios.lines.flatMap(l => l.tables);
const horasDe = codigo => dados.horas.filter(h => h.viagem === codigo).sort((a, b) => a.seq - b.seq);

test('o código da viagem junta linha, dias, sentido, hora de partida e o desempate', () => {
	assert.equal(codigoViagem('901', 'uteis', 0, 455, 2), '901-U-0-0735-2');
	assert.equal(codigoViagem('903', 'fds', 1, 1450, 1), '903-F-1-2410-1');
});

test('os códigos das viagens são únicos e há 6 desempates', () => {
	const codigos = dados.viagens.map(v => v.codigo);
	assert.equal(new Set(codigos).size, codigos.length);
	assert.equal(codigos.filter(c => c.endsWith('-2')).length, 6);
});

test('entram todas as viagens e todas as horas dos JSON', () => {
	assert.equal(dados.viagens.length, tabelas.reduce((n, t) => n + t.trips.length, 0));
	const horas = tabelas.reduce((n, t) => n + t.trips.reduce((m, tr) => m + tr.t.filter(h => h !== null).length, 0), 0);
	assert.equal(dados.horas.length, horas);
});

test('a ida é a tabela que começa na primeira paragem do traçado', () => {
	const sentidos901 = dados.viagens.filter(v => v.linha === '901');
	const porTabela = horarios.lines.find(l => l.number === '901').tables.map(t => t.trips.length);
	const esperado = [0, 0, 1, 1].flatMap((s, i) => Array(porTabela[i]).fill(s));
	assert.deepEqual(sentidos901.map(v => v.sentido), esperado);
});

test('com a nota X a viagem para em Vila Franca de Xira e não na estação CP', () => {
	const comX = dados.viagens.filter(v => v.notas.includes('X'));
	assert.ok(comX.length > 0);
	for (const v of comX) {
		const nomes = horasDe(v.codigo).map(h => h.paragem);
		assert.ok(!nomes.includes('Vila Franca de Xira (Estação CP)'), v.codigo);
		assert.ok(nomes.includes('Vila Franca de Xira'), v.codigo);
	}
});

test('uma viagem que passa da meia-noite continua a contar os minutos (passa de 1440)', () => {
	const tardia = dados.viagens.find(v => horasDe(v.codigo)[0].minutos === 23 * 60 + 40);
	assert.ok(tardia);
	const minutos = horasDe(tardia.codigo).map(h => h.minutos);
	assert.deepEqual(minutos, [...minutos].sort((a, b) => a - b));
	assert.ok(minutos.at(-1) > 1440);
});

test('as horas de cada viagem seguem a ordem das paragens (seq 1, 2, 3…)', () => {
	const v = dados.viagens.find(x => x.codigo === '901-U-0-0515-1');
	assert.deepEqual(horasDe(v.codigo).map(h => h.seq), [1, 2, 3, 4, 5, 6, 7, 8, 9]);
});

test('paragens: as 28 dos horários e as 12 do OpenStreetMap', () => {
	assert.equal(dados.paragens.filter(p => p.osm_id === null).length, 28);
	assert.equal(dados.paragens.filter(p => p.osm_id !== null).length, 12);
});

test('percurso: ordem 10, 20, 30… por linha e sentido', () => {
	const ida901 = dados.percurso.filter(p => p.linha === '901' && p.sentido === 0);
	assert.deepEqual(ida901.map(p => p.ordem), [10, 20, 30, 40, 50, 60, 70, 80, 90, 100]);
	assert.equal(ida901[0].paragem, 'Coruche (Terminal)');
});

test('a nota N existe mas não aparece; as outras aparecem', () => {
	assert.equal(dados.notas.N.mostrar, false);
	for (const [codigo, nota] of Object.entries(dados.notas))
		if (codigo !== 'N') assert.equal(nota.mostrar, true, codigo);
});

test('o SQL escapa as plicas e sobe a versão dos horários', () => {
	assert.equal(sqlTexto("O'Neill"), "'O''Neill'");
	const sql = paraSql(dados, horarios.source);
	assert.ok(sql.startsWith('begin;'));
	assert.match(sql, /update public\.versao_horarios set versao = versao \+ 1/);
	assert.ok(sql.trimEnd().endsWith('commit;'));
});

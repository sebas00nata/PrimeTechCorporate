// Horários no Supabase: node --test base-dados/testes/horarios.test.mjs
// Precisa da secção 1 do base-dados/README.md feita (001_horarios.sql + dados/horarios.sql).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { rest, rpc } from './supabase.mjs';

const raw = new URL('../../app/BussTrack/Resources/Raw/', import.meta.url);
const horariosJson = JSON.parse(readFileSync(fileURLToPath(new URL('horarios_ribatejana.json', raw)), 'utf8'));
const viagensJson = horariosJson.lines.flatMap(l => l.tables).reduce((n, t) => n + t.trips.length, 0);

const { estado, json: dados } = await rpc('dados_app');

test('dados_app responde a quem não tem sessão', () => {
	assert.equal(estado, 200, JSON.stringify(dados));
});

test('dados_app tem as 5 linhas e todas as viagens dos JSON', () => {
	assert.deepEqual(dados.linhas.map(l => l.numero), ['901', '902', '903', '919', '942']);
	assert.equal(dados.linhas.reduce((n, l) => n + l.viagens.length, 0), viagensJson);
});

test('a primeira viagem da 901 tem as 9 horas, pela ordem das paragens', () => {
	const v = dados.linhas[0].viagens.find(x => x.codigo === '901-U-0-0515-1');
	assert.ok(v);
	assert.equal(v.horas.length, 9);
	assert.deepEqual(v.horas[0], ['Coruche (Terminal)', 315]);
	assert.equal(v.dias, 'uteis');
	assert.equal(v.sentido, 0);
});

test('cada linha traz a cor, o traçado e as paragens da ida', () => {
	const l = dados.linhas[0];
	assert.match(l.cor, /^#[0-9A-Fa-f]{6}$/);
	assert.ok(l.tracado.length > 100);
	assert.equal(l.tracado[0].length, 2);
	assert.equal(l.paragens[0].nome, 'Coruche (Terminal)');
	assert.equal(typeof l.paragens[0].lat, 'number');
});

test('as paragens do mapa são as 12 do OpenStreetMap', () => {
	assert.equal(dados.paragens_mapa.length, 12);
	assert.ok(dados.paragens_mapa.every(p => typeof p.osm_id === 'number'));
});

test('as notas vêm com o texto e se aparecem', () => {
	assert.equal(dados.notas.A.texto, 'Só em período escolar');
	assert.equal(dados.notas.N.mostrar, false);
	assert.ok(dados.versao >= 1);
});

test('quem não tem sessão não consegue criar linhas', async () => {
	const r = await rest('/linhas', { method: 'POST', corpo: { numero: '999', nome: 'X', cor: '#000000', tracado: [] } });
	assert.ok([401, 403].includes(r.estado), `estado ${r.estado}`);
});

test('quem não tem sessão não consegue mudar viagens', async () => {
	const r = await rest('/viagens?codigo=eq.901-U-0-0515-1', {
		method: 'PATCH', corpo: { notas: 'A' }, headers: { Prefer: 'return=representation' },
	});
	assert.ok([401, 403].includes(r.estado) || (r.estado === 200 && r.json.length === 0), `estado ${r.estado} ${JSON.stringify(r.json)}`);
	const depois = await rest('/viagens?codigo=eq.901-U-0-0515-1&select=notas');
	assert.equal(depois.json[0].notas, '');
});

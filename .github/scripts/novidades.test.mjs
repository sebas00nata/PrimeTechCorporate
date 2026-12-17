// Testes do gerador das Novidades do README: node --test .github/scripts/novidades.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { areaDosFicheiros, escolherCommits, tabelaNovidades, substituirSecao } from './novidades.mjs';

test('a área vem das pastas mexidas', () => {
  assert.equal(areaDosFicheiros(['app/BussTrack/Views/MapPage.xaml.cs']), 'App');
  assert.equal(areaDosFicheiros(['busstrack/index.html']), 'Site BussTrack');
  assert.equal(areaDosFicheiros(['site-empresa/sobre.html']), 'Site da empresa');
  assert.equal(areaDosFicheiros(['base-dados/migracoes/004_ceo.sql']), 'Base de dados');
  assert.equal(areaDosFicheiros(['documentacao/README.md']), 'Documentação');
  assert.equal(areaDosFicheiros(['README.md', '.gitignore']), 'Repositório');
});

test('várias áreas ficam juntas, pela ordem das pastas', () => {
  assert.equal(areaDosFicheiros(['busstrack/a.js', 'app/b.cs', 'busstrack/c.js']), 'App, Site BussTrack');
});

test('a pasta antiga apresentacao/ conta como Documentação', () => {
  assert.equal(areaDosFicheiros(['apresentacao/index.html']), 'Documentação');
});

test('a pasta hub/ é o PrimeTech Hub', () => {
  assert.equal(areaDosFicheiros(['hub/README.md']), 'PrimeTech Hub');
});

test('mais de duas áreas ficam como Vários', () => {
  assert.equal(areaDosFicheiros(['app/a', 'busstrack/b', 'base-dados/c']), 'Vários');
});

test('ignora junções, commits do robô e as junções ao main', () => {
  const commits = [
    { hash: 'a1', autor: 'sebas00nata', assunto: 'Fotos da equipa', pais: 1 },
    { hash: 'a2', autor: 'sebas00nata', assunto: 'Junta ao main o logótipo', pais: 1 },
    { hash: 'a3', autor: 'github-actions[bot]', assunto: 'Atualiza as novidades do README', pais: 1 },
    { hash: 'a4', autor: 'David', assunto: 'Merge branch x', pais: 2 },
    { hash: 'a5', autor: 'David', assunto: 'Novo rodapé', pais: 1 },
    { hash: 'a6', autor: 'Sebas', assunto: 'Junta o PrimeTech Hub', pais: 1 },
  ];
  assert.deepEqual(escolherCommits(commits, 10).map(c => c.hash), ['a1', 'a5', 'a6']);
});

test('fica só com o número pedido', () => {
  const commits = Array.from({ length: 15 }, (_, i) => ({ hash: 'h' + i, autor: 'x', assunto: 's' + i, pais: 1 }));
  assert.equal(escolherCommits(commits, 10).length, 10);
});

test('a tabela tem data portuguesa, área, frase com link e escapa a barra vertical', () => {
  const t = tabelaNovidades([
    { hash: 'abcdef1234567', data: '2026-12-17', area: 'App', assunto: 'Mapa | mais rápido' },
  ], 'https://github.com/dono/repo');
  assert.match(t, /\| Data \| Área \| Mudança \|/);
  assert.match(t, /\| 17\/12\/2026 \| App \| \[Mapa \\\| mais rápido\]\(https:\/\/github\.com\/dono\/repo\/commit\/abcdef1234567\) \|/);
});

test('substitui só o que está entre os marcadores', () => {
  const readme = 'antes\n<!-- novidades:inicio -->\nvelho\n<!-- novidades:fim -->\ndepois\n';
  assert.equal(substituirSecao(readme, 'novidades', 'novo'),
    'antes\n<!-- novidades:inicio -->\nnovo\n<!-- novidades:fim -->\ndepois\n');
});

test('sem marcadores, dá erro em vez de estragar o README', () => {
  assert.throws(() => substituirSecao('sem nada', 'novidades', 'x'), /marcadores/);
});

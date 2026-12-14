// Passar a sessão do site para a app, e apagar a conta: node --test base-dados/testes/sessao.test.mjs
// Precisa das secções 1 a 3 do base-dados/README.md feitas (e "Confirm email" desligado).
// Cria uma conta de teste e apaga-a no fim.
import { test, after } from 'node:test';
import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';
import { auth, rest, rpc, funcao, emailDeTeste } from './supabase.mjs';

const email = emailDeTeste();
const palavraPasse = randomBytes(18).toString('base64url');

// S1 = a sessão "do site"; S2 = a sessão nova "da app".
let s1;
let s2;
let codigo;

after(async () => {
	const token = s2?.access_token ?? s1?.access_token;
	if (token) await funcao('apagar-conta', {}, token);
});

test('criar conta devolve logo uma sessão (confirmação do email desligada)', async () => {
	const r = await auth('/signup', { method: 'POST', corpo: { email, password: palavraPasse, data: { nome: 'Teste Sessão' } } });
	assert.equal(r.estado, 200, JSON.stringify(r.json));
	assert.ok(r.json.access_token, 'sem sessão: "Confirm email" ainda está ligado?');
	s1 = r.json;
});

test('o perfil foi criado com o nome', async () => {
	const r = await rpc('meu_perfil', {}, s1.access_token);
	assert.equal(r.estado, 200, JSON.stringify(r.json));
	assert.equal(r.json[0].nome, 'Teste Sessão');
	assert.equal(r.json[0].plano, 'gratuito');
});

test('com sessão, criar_codigo_app devolve um código de 43 caracteres', async () => {
	const r = await rpc('criar_codigo_app', {}, s1.access_token);
	assert.equal(r.estado, 200, JSON.stringify(r.json));
	assert.match(r.json, /^[A-Za-z0-9_-]{43}$/);
	codigo = r.json;
});

test('entrar-com-codigo troca o código por uma sessão nova', async () => {
	const r = await funcao('entrar-com-codigo', { codigo });
	assert.equal(r.estado, 200, JSON.stringify(r.json));
	assert.ok(r.json.access_token && r.json.refresh_token && r.json.expires_at);
	assert.notEqual(r.json.refresh_token, s1.refresh_token);
	s2 = r.json;
});

test('o mesmo código não serve duas vezes', async () => {
	const r = await funcao('entrar-com-codigo', { codigo });
	assert.equal(r.estado, 400);
	assert.deepEqual(r.json, { erro: 'codigo_invalido' });
});

test('um código mal formado é recusado', async () => {
	const r = await funcao('entrar-com-codigo', { codigo: 'x' });
	assert.equal(r.estado, 400);
	assert.deepEqual(r.json, { erro: 'codigo_invalido' });
});

test('sem sessão não se veem perfis, favoritas nem códigos', async () => {
	// Sem permissão nenhuma (401/403, o normal nos projetos novos) ou uma lista vazia: as duas servem.
	for (const tabela of ['perfis', 'favoritas', 'codigos_app']) {
		const r = await rest(`/${tabela}?select=*`);
		assert.ok([401, 403].includes(r.estado) || (r.estado === 200 && r.json.length === 0), `${tabela}: ${r.estado} ${JSON.stringify(r.json)}`);
	}
});

test('terminar a sessão do site (local) não termina a da app', async () => {
	const sair = await auth('/logout?scope=local', { method: 'POST', token: s1.access_token });
	assert.equal(sair.estado, 204, JSON.stringify(sair.json));
	const eu = await auth('/user', { token: s2.access_token });
	assert.equal(eu.estado, 200);
	assert.equal(eu.json.email, email);
	// E a sessão da app continua a renovar-se.
	const renovar = await auth('/token?grant_type=refresh_token', { method: 'POST', corpo: { refresh_token: s2.refresh_token } });
	assert.equal(renovar.estado, 200, JSON.stringify(renovar.json));
	s2 = renovar.json;
});

test('apagar-conta apaga a conta', async () => {
	const r = await funcao('apagar-conta', {}, s2.access_token);
	assert.equal(r.estado, 200, JSON.stringify(r.json));
	assert.deepEqual(r.json, { apagada: true });
	const entrar = await auth('/token?grant_type=password', { method: 'POST', corpo: { email, password: palavraPasse } });
	assert.equal(entrar.estado, 400);
	s1 = s2 = undefined;
});

test('apagar-conta sem sessão é recusado', async () => {
	const r = await funcao('apagar-conta', {});
	assert.equal(r.estado, 401);
});

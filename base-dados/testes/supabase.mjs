// Ajudante dos testes por HTTP. Só usa a chave publishable (pública: o que ela consegue fazer
// é o que as regras RLS deixam). Nunca pôr aqui a chave secreta.
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

export const URL_SUPABASE = 'https://ztakaiyppqqxpqcdwxmf.supabase.co';
export const CHAVE = 'sb_publishable_4g309pJf8slownoZR-A0RA_WQh51RiM';

/**
 * Um email de teste novo: o de BT_TESTE_EMAIL (variável de ambiente, ou PAP\Chaves\testes.env,
 * fora do repositório) com "+teste<n>".
 * O Supabase recusa domínios de exemplo (example.com), por isso usa-se um endereço real do autor.
 */
export function emailDeTeste() {
	let email = process.env.BT_TESTE_EMAIL?.trim();
	if (!email) {
		const ficheiro = new URL('../../../../Chaves/testes.env', import.meta.url);
		const linha = readFileSync(fileURLToPath(ficheiro), 'utf8').split(/\r?\n/).find(l => l.startsWith('BT_TESTE_EMAIL='));
		email = linha?.slice('BT_TESTE_EMAIL='.length).trim();
	}
	if (!email || !email.includes('@')) throw new Error('Falta BT_TESTE_EMAIL em PAP\\Chaves\\testes.env');
	const [nome, dominio] = email.split('@');
	return `${nome}+teste${Date.now()}@${dominio}`;
}

function cabecalhos(token, extra = {}) {
	const h = { apikey: CHAVE, 'Content-Type': 'application/json', ...extra };
	if (token) h.Authorization = `Bearer ${token}`;
	return h;
}

async function pedir(caminho, { method = 'GET', corpo, token, headers } = {}) {
	const resposta = await fetch(URL_SUPABASE + caminho, {
		method,
		headers: cabecalhos(token, headers),
		body: corpo === undefined ? undefined : JSON.stringify(corpo),
	});
	const texto = await resposta.text();
	let json = null;
	try { json = texto ? JSON.parse(texto) : null; } catch { json = texto; }
	return { estado: resposta.status, json };
}

/** Pedido à API REST das tabelas, ex.: rest('/linhas?select=numero'). */
export const rest = (caminho, opcoes) => pedir('/rest/v1' + caminho, opcoes);

/** Chama uma função da base de dados (POST /rest/v1/rpc/<nome>). */
export const rpc = (nome, corpo = {}, token) => pedir('/rest/v1/rpc/' + nome, { method: 'POST', corpo, token });

/** Pedido ao Auth, ex.: auth('/signup', { corpo }). */
export const auth = (caminho, opcoes) => pedir('/auth/v1' + caminho, opcoes);

/** Chama uma Edge Function (POST /functions/v1/<nome>). */
export const funcao = (nome, corpo = {}, token) => pedir('/functions/v1/' + nome, { method: 'POST', corpo, token });

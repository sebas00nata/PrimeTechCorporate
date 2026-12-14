// =====================================================================
// BussTrack · Edge Function "entrar-com-codigo"
// A app troca o código de uso único (criado no site por criar_codigo_app) por uma sessão
// NOVA, só dela. A sessão do site não é copiada: o Supabase revoga a sessão toda quando um
// refresh_token é reutilizado, e isso fechava as duas.
//
// Publicar com "Enforce JWT verification" DESLIGADO: é chamada antes de haver sessão.
// Pedido:   POST { "codigo": "<43 caracteres>" }   (cabeçalho apikey = chave publishable)
// Resposta: 200 { access_token, refresh_token, expires_at } · 400 { erro: "codigo_invalido" }
// =====================================================================
import { createClient } from 'npm:@supabase/supabase-js@2';

// As chaves novas (SUPABASE_*_KEYS, um JSON { nome: chave }) primeiro; as antigas só se faltarem.
function chave(novas: string, antiga: string): string {
	try {
		const primeira = Object.values(JSON.parse(Deno.env.get(novas) ?? '{}'))[0];
		if (typeof primeira === 'string' && primeira) return primeira;
	} catch { /* segue para a antiga */ }
	return Deno.env.get(antiga)!;
}

const URL_SUPABASE = Deno.env.get('SUPABASE_URL')!;
const CHAVE_ANON = chave('SUPABASE_PUBLISHABLE_KEYS', 'SUPABASE_ANON_KEY');
const CHAVE_SERVICO = chave('SUPABASE_SECRET_KEYS', 'SUPABASE_SERVICE_ROLE_KEY');

// 32 bytes em base64url: 43 caracteres. Não se adivinha e expira em 60 s.
const FORMATO = /^[A-Za-z0-9_-]{43}$/;
const SEM_SESSAO_GUARDADA = { auth: { persistSession: false, autoRefreshToken: false } };

const responder = (estado: number, corpo: unknown) =>
	new Response(JSON.stringify(corpo), { status: estado, headers: { 'Content-Type': 'application/json' } });

const invalido = () => responder(400, { erro: 'codigo_invalido' });
const interno = (onde: string, erro: unknown) => {
	console.error(`entrar-com-codigo: ${onde}`, erro);
	return responder(500, { erro: 'interno' });
};

Deno.serve(async (pedido) => {
	if (pedido.method !== 'POST') return responder(405, { erro: 'metodo' });

	let codigo: unknown;
	try {
		({ codigo } = await pedido.json());
	} catch {
		return invalido();
	}
	if (typeof codigo !== 'string' || !FORMATO.test(codigo)) return invalido();

	const admin = createClient(URL_SUPABASE, CHAVE_SERVICO, SEM_SESSAO_GUARDADA);

	// Marca o código como usado e devolve a conta (null se não existe, já foi usado ou expirou).
	const { data: utilizadorId, error: erroTroca } = await admin.rpc('trocar_codigo_app', { codigo });
	if (erroTroca) return interno('trocar_codigo_app', erroTroca);
	if (!utilizadorId) return invalido();

	const { data: conta, error: erroConta } = await admin.auth.admin.getUserById(utilizadorId);
	if (erroConta || !conta.user?.email) return interno('getUserById', erroConta);

	// Um link mágico gerado aqui e logo verificado: cria a sessão nova sem enviar email nenhum.
	const { data: link, error: erroLink } = await admin.auth.admin.generateLink({ type: 'magiclink', email: conta.user.email });
	if (erroLink || !link.properties?.hashed_token) return interno('generateLink', erroLink);

	const publico = createClient(URL_SUPABASE, CHAVE_ANON, SEM_SESSAO_GUARDADA);
	const { data: entrada, error: erroEntrada } = await publico.auth.verifyOtp({
		token_hash: link.properties.hashed_token,
		type: 'email',
	});
	if (erroEntrada || !entrada.session) return interno('verifyOtp', erroEntrada);

	const { access_token, refresh_token, expires_at } = entrada.session;
	return responder(200, { access_token, refresh_token, expires_at });
});

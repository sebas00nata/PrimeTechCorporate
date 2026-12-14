// =====================================================================
// BussTrack · Edge Function "apagar-conta"
// Apaga a conta de quem pede (o perfil, as favoritas e os códigos vão atrás: on delete cascade).
// A Google Play obriga a poder apagar a conta dentro da app e por uma página web.
//
// Publicar com "Enforce JWT verification" DESLIGADO: a sessão é confirmada aqui dentro
// (auth.getUser), o que funciona com as chaves novas e as antigas.
// Pedido:   POST, cabeçalho Authorization: Bearer <access_token do utilizador>
// Resposta: 200 { apagada: true } · 401 sem sessão · 403 { erro: "conta_de_condutor" }
// =====================================================================
import { createClient } from 'npm:@supabase/supabase-js@2';

// A chave nova (SUPABASE_SECRET_KEYS, um JSON { nome: chave }) primeiro; a antiga só se faltar.
function chave(novas: string, antiga: string): string {
	try {
		const primeira = Object.values(JSON.parse(Deno.env.get(novas) ?? '{}'))[0];
		if (typeof primeira === 'string' && primeira) return primeira;
	} catch { /* segue para a antiga */ }
	return Deno.env.get(antiga)!;
}

const URL_SUPABASE = Deno.env.get('SUPABASE_URL')!;
const CHAVE_SERVICO = chave('SUPABASE_SECRET_KEYS', 'SUPABASE_SERVICE_ROLE_KEY');

// O site (publicado e em desenvolvimento). A app não precisa de CORS.
const ORIGENS = ['https://sebas00nata.github.io', 'http://localhost:5500'];

function cors(origem: string | null): Record<string, string> {
	return {
		'Access-Control-Allow-Origin': origem && ORIGENS.includes(origem) ? origem : ORIGENS[0],
		'Access-Control-Allow-Headers': 'authorization, apikey, content-type, x-client-info',
		'Access-Control-Allow-Methods': 'POST, OPTIONS',
		Vary: 'Origin',
	};
}

Deno.serve(async (pedido) => {
	const cabecalhos = cors(pedido.headers.get('Origin'));
	const responder = (estado: number, corpo: unknown) =>
		new Response(JSON.stringify(corpo), { status: estado, headers: { ...cabecalhos, 'Content-Type': 'application/json' } });

	if (pedido.method === 'OPTIONS') return new Response('ok', { headers: cabecalhos });
	if (pedido.method !== 'POST') return responder(405, { erro: 'metodo' });

	const token = (pedido.headers.get('Authorization') ?? '').replace(/^Bearer\s+/i, '');
	if (!token) return responder(401, { erro: 'sem_sessao' });

	const admin = createClient(URL_SUPABASE, CHAVE_SERVICO, { auth: { persistSession: false, autoRefreshToken: false } });
	const { data, error } = await admin.auth.getUser(token);
	if (error || !data.user) return responder(401, { erro: 'sem_sessao' });

	// As contas dos condutores só a administração as corta (e nunca se apagam).
	if (data.user.email?.endsWith('@condutores.busstrack.invalid')) return responder(403, { erro: 'conta_de_condutor' });

	const { error: erroApagar } = await admin.auth.admin.deleteUser(data.user.id);
	if (erroApagar) {
		console.error('apagar-conta: deleteUser', erroApagar);
		return responder(500, { erro: 'interno' });
	}
	return responder(200, { apagada: true });
});

/* =========================================================
   BUSSTRACK - supabase.js

   A ligação ao servidor do BussTrack (Supabase): as contas
   são as mesmas no site e na app.

   A chave daqui é a "publishable": é pública de propósito e
   só consegue o que as regras da base de dados (RLS) deixam.
   A chave secreta NUNCA vem para o site.

   Tem de ser carregado DEPOIS do supabase-js (cdn.jsdelivr.net)
   e ANTES do conta.js.
   ========================================================= */

(function () {
    var URL_SUPABASE = 'https://ztakaiyppqqxpqcdwxmf.supabase.co';
    var CHAVE = 'sb_publishable_4g309pJf8slownoZR-A0RA_WQh51RiM';

    // Onde está o site (para os links dos emails e o "Abrir na app").
    // Em testes (npx http-server busstrack -p 5500) é o próprio localhost.
    window.BT_SITE_URL = location.hostname === 'localhost'
        ? location.origin + '/'
        : 'https://sebas00nata.github.io/PrimeTechCorporate/busstrack/';

    if (!window.supabase || !window.supabase.createClient) return;   // sem rede: o site funciona sem contas

    window.btSupabase = window.supabase.createClient(URL_SUPABASE, CHAVE, {
        auth: {
            persistSession: true,       // fica com sessão ao voltar ao site
            autoRefreshToken: true,
            detectSessionInUrl: true    // o link do email "Esqueci-me da palavra-passe"
        }
    });
})();

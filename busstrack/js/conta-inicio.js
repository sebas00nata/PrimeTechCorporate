/* =========================================================
   BUSSTRACK - conta-inicio.js  (só no index.html)

   O início só precisa do servidor das contas para mostrar
   "Olá, nome" a quem já entrou. Quem não tem sessão neste
   browser não descarrega o supabase-js (cerca de 220 KB de
   código): vê "Entrar", que já está no HTML.

   Se mudares a versão do supabase-js, muda-a também aqui
   (o endereço e o "integrity" são os mesmos do login.html).
   ========================================================= */

(function () {
    var SUPABASE = 'https://cdn.jsdelivr.net/npm/@supabase/supabase-js@2.120.0/dist/umd/supabase.js';
    var INTEGRITY = 'sha384-52qrr4g2otI6DO3GY9aVkrMvpcIQmZsUFXzMF3SqV/x7cWDxfdXmNBaNj1lio1MV';

    // O Supabase guarda a sessão no localStorage em "sb-<projeto>-auth-token"
    function temSessao() {
        try {
            return Object.keys(localStorage).some(function (k) { return /^sb-.+-auth-token/.test(k); });
        } catch (e) { return false; }
    }

    // Links dos emails: trazem a sessão no endereço
    function vemDeEmail() {
        return /access_token=|error_code=/.test(location.hash) || /[?&]code=/.test(location.search);
    }

    function carregar(src, integrity) {
        var s = document.createElement('script');
        s.src = src;
        s.async = false;                // correm pela ordem em que são postos
        if (integrity) { s.integrity = integrity; s.crossOrigin = 'anonymous'; }
        document.head.appendChild(s);
    }

    if (temSessao() || vemDeEmail()) {
        carregar(SUPABASE, INTEGRITY);
        carregar('js/supabase.js');
        carregar('js/conta.js');
    }
})();

// Ao pousar o rato em "Entrar" ou nos botões dos planos, a página de login
// começa logo a descarregar (Chrome e Edge; os outros ignoram)
(function () {
    if (!(window.HTMLScriptElement && HTMLScriptElement.supports && HTMLScriptElement.supports('speculationrules'))) return;
    var regras = document.createElement('script');
    regras.type = 'speculationrules';
    regras.textContent = JSON.stringify({
        prefetch: [{ where: { href_matches: './login.html*' }, eagerness: 'moderate' }]
    });
    document.head.appendChild(regras);
})();

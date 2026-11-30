/* =========================================================
   BUSSTRACK - tema.js

   Botão para trocar entre o modo noturno e o modo claro.

   - O tema é o atributo data-theme da página: "dark" ou "light".
     As cores de cada modo estão no style.css (secção 16).
   - O primeiro tema é escolhido logo no <head> do index.html
     (antes de a página aparecer, para não piscar).
   - A escolha fica guardada no browser (localStorage).
   ========================================================= */

(function () {
    var root = document.documentElement;
    var KEY = 'bt-theme';
    var btn = document.querySelector('.theme-toggle');
    var metaColor = document.querySelector('meta[name="theme-color"]');
    var t = window.BT_t || function (s) { return s; };

    // Cor da barra do browser no telemóvel, em cada modo
    var BAR_COLOR = { dark: '#0b1b2a', light: '#ffffff' };

    function current() {
        return root.getAttribute('data-theme') === 'light' ? 'light' : 'dark';
    }

    // Atualiza o botão: o ícone e o texto mostram o modo para onde vais
    function updateButton() {
        if (!btn) return;
        var label = current() === 'dark' ? 'Mudar para modo claro' : 'Mudar para modo noturno';
        btn.setAttribute('aria-label', t(label));
        btn.setAttribute('title', t(label));
        if (metaColor) metaColor.setAttribute('content', BAR_COLOR[current()]);
    }

    function apply(theme) {
        root.setAttribute('data-theme', theme);
        try { localStorage.setItem(KEY, theme); } catch (e) { /* sem localStorage: só esta visita */ }
        updateButton();
    }

    updateButton();
    if (!btn) return;

    btn.addEventListener('click', function () {
        var next = current() === 'dark' ? 'light' : 'dark';

        // Browsers recentes: a troca de cores é feita com um desvanecer suave
        // (o browser tira uma "fotografia" da página e cruza as duas)
        var reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        if (document.startViewTransition && !reduce) {
            document.startViewTransition(function () { apply(next); });
        } else {
            apply(next);
        }
    });
})();

/* =========================================================
   Cursor: um pontinho em vez da seta do rato
   ---------------------------------------------------------
   - Só nos computadores com rato (no telemóvel não há cursor).
   - O pontinho está "fixed" e com pointer-events: none, por isso
     não ocupa espaço nem tapa cliques.
   - Segue o rato sem atraso (sem animação a correr atrás dele).
   - Pontinho simples, sem contorno; nas caixas de texto volta o
     cursor normal para se ver onde se escreve.
   ========================================================= */
(function () {
    'use strict';

    var temRato = window.matchMedia('(hover: hover) and (pointer: fine)');
    if (!temRato.matches) return;

    var ESCRITA = 'input:not([type="button"]):not([type="submit"]):not([type="checkbox"]):not([type="radio"]):not([type="range"]), textarea, [contenteditable="true"]';

    var ponto = document.createElement('div');
    ponto.className = 'cursor-ponto';
    ponto.setAttribute('aria-hidden', 'true');

    function arrancar() {
        document.body.appendChild(ponto);
        document.documentElement.classList.add('tem-cursor-ponto');
    }

    var x = 0, y = 0, pedido = 0;

    function desenhar() {
        pedido = 0;
        ponto.style.transform = 'translate3d(' + x + 'px,' + y + 'px,0)';
    }

    document.addEventListener('pointermove', function (e) {
        if (e.pointerType && e.pointerType !== 'mouse') return;
        x = e.clientX;
        y = e.clientY;
        ponto.classList.add('is-visivel');
        if (!pedido) pedido = requestAnimationFrame(desenhar);
    }, { passive: true });

    // Cor do fundo por baixo do rato: sobe pelos elementos até achar um
    // fundo pintado. Devolve true se esse fundo for claro.
    function fundoClaro(el) {
        for (; el && el.nodeType === 1; el = el.parentElement) {
            var c = getComputedStyle(el).backgroundColor.match(/[\d.]+/g);
            if (!c || (c.length > 3 && +c[3] < 0.5)) continue;
            var lin = c.slice(0, 3).map(function (v) {
                v = v / 255;
                return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4);
            });
            return 0.2126 * lin[0] + 0.7152 * lin[1] + 0.0722 * lin[2] > 0.3;
        }
        return document.documentElement.getAttribute('data-theme') === 'light';
    }

    document.addEventListener('pointerover', function (e) {
        var alvo = e.target instanceof Element ? e.target : null;
        // Nas caixas de texto o pontinho esconde-se (fica o cursor de escrita)
        ponto.classList.toggle('is-escrita', !!(alvo && alvo.closest(ESCRITA)));
        ponto.classList.toggle('is-claro', fundoClaro(alvo));
    }, { passive: true });

    // Depois de um clique o fundo pode mudar (ex.: trocar de tema)
    document.addEventListener('click', function () {
        setTimeout(function () {
            ponto.classList.toggle('is-claro', fundoClaro(document.elementFromPoint(x, y)));
        }, 500);
    });

    // O rato saiu da janela: o pontinho esconde-se
    document.documentElement.addEventListener('mouseleave', function () {
        ponto.classList.remove('is-visivel');
    });

    if (document.body) arrancar();
    else document.addEventListener('DOMContentLoaded', arrancar);
})();

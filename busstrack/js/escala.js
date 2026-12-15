/* =========================================================
   escala.js - ecrãs muito grandes (ex.: monitor 4K 3840x2160)

   O site foi desenhado para ecrãs até ~1920x1080. Num monitor 4K
   com o Windows a 100% (ou 125%) tudo ficava pequenino no meio.

   Em ecrãs com mais de 2800 px de largura este script faz a
   página crescer, como se fosse um ecrã Full HD ampliado:
   copia as regras do CSS que usam "px" com os valores
   multiplicados (2x num ecrã 3840x2160) e põe a cópia no fim
   da página, para ganhar às regras originais.

   Porque não "zoom" no CSS? O GSAP (ScrollTrigger) mede a página
   com unidades misturadas quando há zoom e a montra do início
   ficava fora do sítio. Assim são píxeis verdadeiros e o GSAP
   continua a medir tudo certo.

   Em ecrãs normais (até 2800 px) não faz nada.
   Tem de vir logo a seguir ao <link> do CSS, sem "defer",
   para correr antes de a página aparecer.
   ========================================================= */
(function () {
    var BASE_W = 1920;     // tamanho para que o site foi desenhado
    var BASE_H = 1080;
    var MIN_W = 2800;      // só a partir desta largura (4K a 100% ou 125%)
    var MAX = 2;           // nunca mais do que 2x

    var style = null;
    var current = 1;

    function factor() {
        var w = window.innerWidth;
        var h = window.innerHeight;
        if (w < MIN_W) return 1;
        // Conta a largura e a altura: o site ocupa o ecrã como num Full HD
        return Math.max(1, Math.min(MAX, w / BASE_W, h / BASE_H));
    }

    function scaleValue(text, s) {
        return text.replace(/(-?\d*\.?\d+)px/g, function (m, n) {
            return +(parseFloat(n) * s).toFixed(3) + 'px';
        });
    }

    // Divide "a, b:is(c, d)" nos seletores de primeiro nível: ["a", "b:is(c, d)"]
    function splitSelectors(text) {
        var parts = [], depth = 0, start = 0;
        for (var i = 0; i < text.length; i++) {
            var c = text[i];
            if (c === '(' || c === '[') depth++;
            else if (c === ')' || c === ']') depth--;
            else if (c === ',' && depth === 0) { parts.push(text.slice(start, i).trim()); start = i + 1; }
        }
        parts.push(text.slice(start).trim());
        return parts;
    }

    // O que está DENTRO de um desenho SVG (texto, linhas...) já cresce sozinho
    // com o desenho: se também lhe aumentássemos os px, crescia duas vezes.
    // Reconhece-se pelo seletor (acaba num elemento de SVG, ex.: ".mapa text")
    // ou, depois de a página carregar, pelo elemento que ele encontra.
    var SVG_TAG = /(^|[\s>+~])(text|tspan|textPath|path|circle|ellipse|rect|line|polyline|polygon|g|use|stop)(?=$|[.#:\[\s])/;
    function insideSvg(selector) {
        var last = selector.split(/[\s>+~]+/).pop();
        if (SVG_TAG.test(' ' + last)) return true;
        var el = null;
        try { el = document.querySelector(selector); } catch (e) { return false; }
        return !!(el && el.ownerSVGElement);
    }

    // Só as declarações com "px" de uma regra (o resto já está no CSS original)
    function scaleRule(rule, s) {
        var decl = rule.style;
        var out = '';
        for (var i = 0; i < decl.length; i++) {
            var prop = decl[i];
            var value = decl.getPropertyValue(prop);
            if (value.indexOf('px') === -1) continue;
            var important = decl.getPropertyPriority(prop) ? ' !important' : '';
            out += prop + ':' + scaleValue(value, s) + important + ';';
        }
        if (!out) return '';
        var selectors = splitSelectors(rule.selectorText).filter(function (sel) { return !insideSvg(sel); });
        return selectors.length ? selectors.join(',') + '{' + out + '}' : '';
    }

    function scaleRules(rules, s) {
        var out = '';
        for (var i = 0; i < rules.length; i++) {
            var r = rules[i];
            if (r.type === 1) {                         // regra normal
                out += scaleRule(r, s);
            } else if (r.type === 4) {                  // @media: a condição fica igual (é sobre o ecrã verdadeiro)
                var inner = scaleRules(r.cssRules, s);
                if (inner) out += '@media ' + r.media.mediaText + '{' + inner + '}';
            } else if (r.type === 12) {                 // @supports
                var sup = scaleRules(r.cssRules, s);
                if (sup) out += '@supports ' + r.conditionText + '{' + sup + '}';
            } else if (r.type === 7) {                  // @keyframes (com o mesmo nome: a cópia ganha)
                if (r.cssText.indexOf('px') !== -1) out += scaleValue(r.cssText, s);
            }
            // @font-face, @import, @view-transition...: não têm tamanhos a mudar
        }
        return out;
    }

    function build(s) {
        // Tamanhos em "rem" (relativos à letra da página) também crescem.
        // Vem primeiro: se o CSS do site mudar a letra do <html> em px, a cópia dele ganha.
        var css = ':root{font-size:' + (100 * s) + '%}';
        for (var i = 0; i < document.styleSheets.length; i++) {
            var sheet = document.styleSheets[i];
            if (sheet.ownerNode === style) continue;
            var rules;
            try { rules = sheet.cssRules; } catch (e) { continue; }   // CSS de outro site (Google Fonts)
            if (rules) css += scaleRules(rules, s);
        }
        return css;
    }

    function apply(force) {
        var s = factor();
        if (s === current && !force) return;
        current = s;
        window.BT_ESCALA = s;
        document.documentElement.toggleAttribute('data-escala', s > 1);
        if (s === 1) {
            if (style) style.textContent = '';
            return;
        }
        if (!style) {
            style = document.createElement('style');
            style.id = 'bt-escala';
            document.head.appendChild(style);
        }
        style.textContent = build(s);
        // Se a janela mudou de tamanho e o GSAP já arrancou, volta a medir a página
        if (!force && window.ScrollTrigger) window.ScrollTrigger.refresh();
    }

    window.BT_ESCALA = 1;
    apply();

    // Já com a página toda carregada, refaz a cópia: assim reconhece também
    // os elementos de SVG que só têm uma classe (ex.: ".rota-etiqueta-texto")
    document.addEventListener('DOMContentLoaded', function () {
        if (current > 1) apply(true);
    });

    // Se a janela mudar de tamanho (ex.: passar para o monitor grande)
    var timer = null;
    window.addEventListener('resize', function () {
        clearTimeout(timer);
        timer = setTimeout(apply, 120);
    });
})();

/* =========================================================
   Início: a palavra do título vai mudando
   ("simplifica" → "conecta" → "acelera").
   Quem pede menos movimento no sistema vê sempre "simplifica".
   Os leitores de ecrã leem sempre a frase completa
   (o texto escondido .sr-only no index.html).
   ========================================================= */
(function () {
    var el = document.querySelector('.palavra');
    if (!el) return;
    if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    var palavras = ['simplifica', 'conecta', 'acelera'];
    var i = 0;

    setInterval(function () {
        if (document.hidden) return;            // não troca com o separador escondido
        el.classList.add('a-sair');
        setTimeout(function () {
            i = (i + 1) % palavras.length;
            el.textContent = palavras[i];
            el.classList.remove('a-sair');
        }, 350);
    }, 2800);
})();

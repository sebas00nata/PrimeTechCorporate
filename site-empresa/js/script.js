// Painel de pré-visualização: diz ao painel em que página estamos
// e repõe a posição do scroll depois de cada atualização
if (window.parent !== window) {
    const pagina = location.pathname.split('/').pop() || 'index.html';
    window.parent.postMessage({ tipo: 'pagina', nome: pagina }, '*');

    window.addEventListener('scroll', () => {
        window.parent.postMessage({ tipo: 'scroll', y: window.scrollY }, '*');
    }, { passive: true });

    window.addEventListener('message', e => {
        if (e.data && e.data.tipo === 'repor') {
            window.scrollTo({ top: e.data.y, behavior: 'instant' });
        }
    });
}

// Secções que aparecem quando chegam ao ecrã (por agora: a equipa, em Sobre nós).
// Só são escondidas aqui, pelo JavaScript: sem ele, ficam sempre visíveis.
(function () {
    var alvos = document.querySelectorAll('.equipa');
    if (!alvos.length || !('IntersectionObserver' in window)) return;
    if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    var obs = new IntersectionObserver(function (entradas) {
        entradas.forEach(function (e) {
            if (e.isIntersecting) {
                e.target.classList.add('visivel');
                obs.unobserve(e.target);
            }
        });
    }, { threshold: 0.2 });

    alvos.forEach(function (el) {
        el.classList.add('revelar');
        obs.observe(el);
    });
})();

// Mapa do produto: com "reduzir movimento" ligado, o autocarro fica parado
(function () {
    if (!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches)) return;
    document.querySelectorAll('svg.map-rota').forEach(function (svg) {
        if (svg.pauseAnimations) svg.pauseAnimations();
    });
})();

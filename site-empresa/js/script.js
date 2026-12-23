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

// Ao pousar o rato num link do site, a página começa logo a descarregar:
// quando se carrega, abre quase de imediato (Chrome e Edge; os outros ignoram)
(function () {
    if (!(window.HTMLScriptElement && HTMLScriptElement.supports && HTMLScriptElement.supports('speculationrules'))) return;
    var regras = document.createElement('script');
    regras.type = 'speculationrules';
    regras.textContent = JSON.stringify({
        prefetch: [{ where: { href_matches: './*.html' }, eagerness: 'moderate' }]
    });
    document.head.appendChild(regras);
})();

// Detalhes que seguem o rato (só em computadores com rato e sem "reduzir movimento")
(function () {
    if (!window.matchMedia) return;
    if (!matchMedia('(hover: hover) and (pointer: fine)').matches) return;
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    // Chama "mover" no máximo uma vez por imagem
    function seguir(zona, mover, sair) {
        var ev = null, pedido = 0;
        zona.addEventListener('pointermove', function (e) {
            ev = e;
            if (!pedido) pedido = requestAnimationFrame(function () {
                pedido = 0;
                if (ev) mover(ev, zona.getBoundingClientRect());
            });
        }, { passive: true });
        zona.addEventListener('pointerleave', function () { ev = null; sair(); });
    }

    // Início: uma luz suave acompanha o rato no lado escuro
    var escuro = document.querySelector('.split-esq');
    if (escuro) {
        var caixa = document.createElement('div');
        caixa.className = 'luz';
        caixa.setAttribute('aria-hidden', 'true');
        var luz = document.createElement('span');
        caixa.appendChild(luz);
        escuro.appendChild(caixa);
        seguir(escuro, function (e, r) {
            luz.style.transform = 'translate(' + (e.clientX - r.left) + 'px,' + (e.clientY - r.top) + 'px)';
            caixa.classList.add('acesa');
        }, function () { caixa.classList.remove('acesa'); });
    }

    // Produto: o telemóvel inclina-se ligeiramente para o rato
    var telemovel = document.querySelector('.pagina-produto .phone');
    if (telemovel) {
        seguir(document.querySelector('main'), function (e, r) {
            var x = (e.clientX - r.left) / r.width - .5;
            var y = (e.clientY - r.top) / r.height - .5;
            telemovel.style.transform = 'perspective(900px) rotateY(' + (x * 10).toFixed(2) + 'deg) rotateX(' + (-y * 8).toFixed(2) + 'deg)';
        }, function () { telemovel.style.transform = ''; });
    }
})();

// Contactos: botão para copiar o email, o telefone e a morada
(function () {
    if (!(navigator.clipboard && navigator.clipboard.writeText)) return;
    document.querySelectorAll('.pagina-contactos .cartao').forEach(function (cartao) {
        var texto = cartao.querySelector('p').innerText.replace(/\s*\n\s*/g, ' ').trim();
        var nome = cartao.querySelector('h2').textContent.toLowerCase();
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'copiar';
        btn.textContent = 'Copiar';
        btn.setAttribute('aria-label', 'Copiar ' + nome);
        var aviso = document.createElement('span');
        aviso.className = 'sr-only';
        aviso.setAttribute('role', 'status');
        var espera = 0;
        btn.addEventListener('click', function () {
            navigator.clipboard.writeText(texto).then(function () { return true; }, function () { return false; }).then(function (ok) {
                btn.textContent = ok ? 'Copiado ✓' : 'Não deu para copiar';
                btn.classList.toggle('copiado', ok);
                aviso.textContent = btn.textContent;
                clearTimeout(espera);
                espera = setTimeout(function () {
                    btn.textContent = 'Copiar';
                    btn.classList.remove('copiado');
                    aviso.textContent = '';
                }, 1800);
            });
        });
        cartao.appendChild(btn);
        cartao.appendChild(aviso);
    });
})();

/* =========================================================
   BUSSTRACK - script.js

   Navegação por secções: destaca a secção que estás a ver
   enquanto fazes scroll, tanto no menu de cima (.nav) como
   nos pontos laterais (.dots). Clicar num link ou num ponto
   leva à secção (o scroll suave está no CSS).
   ========================================================= */

(function () {
    var navbar = document.querySelector('.navbar');
    var nav = document.querySelector('.nav');
    var links = Array.prototype.slice.call(
        document.querySelectorAll('.nav a[href^="#"], .dots a[href^="#"]')
    );

    // Agrupa os links por secção: o mesmo id tem um link no menu e um ponto
    var items = [];
    links.forEach(function (link) {
        var id = link.getAttribute('href');
        var item = items.filter(function (i) { return i.id === id; })[0];

        if (!item) {
            if (!document.querySelector(id)) return;
            item = { id: id, links: [] };
            items.push(item);
        }
        item.links.push(link);
    });

    if (!items.length) return;

    var current = null;
    var ticking = false;

    function setActive(item) {
        if (item === current) return;
        current = item;

        items.forEach(function (i) {
            var isActive = i === item;
            i.links.forEach(function (link) {
                link.classList.toggle('active', isActive);
                if (isActive) link.setAttribute('aria-current', 'true');
                else link.removeAttribute('aria-current');
            });
        });

        // No telemóvel o menu de cima desliza: mantém o link ativo visível
        var navLink = item.links.filter(function (l) { return nav && nav.contains(l); })[0];
        if (navLink && nav.scrollWidth > nav.clientWidth) {
            nav.scrollTo({
                left: navLink.offsetLeft - (nav.clientWidth - navLink.clientWidth) / 2,
                behavior: 'smooth'
            });
        }
    }

    // Posição de scroll que se está a ver. Com o scroll suave do GSAP
    // (ScrollSmoother) a página desliza atrás do scroll "verdadeiro".
    function scrollPos() {
        var s = window.ScrollSmoother && ScrollSmoother.get();
        return s ? s.scrollTop() : window.scrollY;
    }

    // Onde começa cada secção na página (em píxeis de scroll) e onde a página acaba.
    // Medir obriga o browser a acabar o layout, por isso só se mede quando a página
    // muda (abrir, mudar de tamanho, o GSAP recalcular) e não a cada imagem do scroll.
    var found = null;
    var line = 0;
    var maxScroll = 0;
    // window.scrollY lido no evento de scroll (aí é de graça). Lido mais tarde, depois
    // de as animações mexerem na página, obrigava o browser a recalcular o layout.
    var targetY = window.scrollY;

    function measure() {
        targetY = window.scrollY;
        // A secção ativa é a última cujo topo já passou desta linha
        // (um pouco abaixo da barra de navegação)
        line = navbar.offsetHeight + window.innerHeight * 0.25;
        maxScroll = document.documentElement.scrollHeight - window.innerHeight;

        // As secções são procuradas de novo: com as animações ligadas,
        // o id "funcionalidades" passa para a última etapa da montra do início
        // (js/animacoes.js). Secções escondidas ficam de fora.
        var pos = scrollPos();
        found = items.map(function (item) {
            return { item: item, el: document.querySelector(item.id) };
        }).filter(function (x) {
            return x.el && x.el.getClientRects().length;
        });

        // Ordem real das secções na página
        found.sort(function (a, b) {
            return a.el.compareDocumentPosition(b.el) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1;
        });
        found.forEach(function (x) { x.top = x.el.getBoundingClientRect().top + pos; });
    }

    function update() {
        ticking = false;
        if (!found) measure();
        if (!found.length) return;

        var pos = scrollPos();
        var active = found[0].item;
        found.forEach(function (x) {
            if (x.top - pos <= line) active = x.item;
        });

        // No fim da página, ativa sempre a última secção (Contactos)
        if (targetY >= maxScroll - 2) active = found[found.length - 1].item;

        setActive(active);
    }

    function onScroll(e) {
        if (e && e.type === 'scroll') targetY = window.scrollY;
        if (!ticking) {
            ticking = true;
            window.requestAnimationFrame(update);
        }
    }

    // A página mudou: mede tudo de novo na próxima imagem
    function remeasure() {
        found = null;
        onScroll();
    }

    window.addEventListener('scroll', onScroll, { passive: true });
    window.addEventListener('resize', remeasure);
    window.addEventListener('load', remeasure);

    // Com o GSAP: mede de novo depois de ele recalcular as posições (a montra muda
    // a altura da página e o marcador das funcionalidades muda de sítio) e
    // atualiza quando o scroll suave assenta (continua depois do último evento de scroll)
    if (window.ScrollTrigger) {
        ScrollTrigger.addEventListener('refresh', remeasure);
        ScrollTrigger.addEventListener('scrollEnd', onScroll);
    }
    update();
})();


/* =========================================================
   Menu hambúrguer (telemóvel)
   Abre/fecha com o botão; fecha ao escolher um link,
   ao carregar fora do menu ou com a tecla Esc.
   ========================================================= */
(function () {
    var toggle = document.querySelector('.menu-toggle');
    var menu = document.getElementById('menu');
    if (!toggle || !menu) return;

    function setOpen(open) {
        menu.classList.toggle('is-open', open);
        toggle.setAttribute('aria-expanded', String(open));
        var t = window.BT_t || function (s) { return s; };
        toggle.setAttribute('aria-label', t(open ? 'Fechar menu' : 'Abrir menu'));
    }

    toggle.addEventListener('click', function () {
        setOpen(!menu.classList.contains('is-open'));
    });

    menu.addEventListener('click', function (e) {
        if (e.target.closest('a')) setOpen(false);
    });

    document.addEventListener('click', function (e) {
        if (!menu.contains(e.target) && !toggle.contains(e.target)) setOpen(false);
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') setOpen(false);
    });

    // Se o ecrã crescer para desktop, o menu volta ao normal
    window.matchMedia('(min-width: 701px)').addEventListener('change', function () {
        setOpen(false);
    });
})();


/* =========================================================
   Vídeo do "Sobre nós" sem o GSAP (por exemplo, sem internet)
   O vídeo não carrega ao abrir a página (preload="none"); com o
   GSAP é o js/animacoes.js que o carrega e toca. Sem ele, toca
   quando a secção está perto do ecrã e pára quando sai.
   ========================================================= */
(function () {
    if (window.gsap && window.ScrollTrigger) return;
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    var video = document.querySelector('.about__bg video');
    if (!video || !('IntersectionObserver' in window)) return;

    new IntersectionObserver(function (entries) {
        if (entries[0].isIntersecting) {
            var p = video.play();
            if (p && p.catch) p.catch(function () {});
        } else {
            video.pause();
        }
    }, { rootMargin: '50% 0px' }).observe(video);
})();


/* =========================================================
   Animações ao fazer scroll
   Os blocos ganham a classe .reveal e, quando entram no ecrã,
   .is-visible (o efeito está no style.css, secção 5c).
   ========================================================= */
(function () {
    // Se o GSAP carregou, as animações são feitas pelo js/animacoes.js
    if (window.gsap && window.ScrollTrigger) return;

    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    // Quem pediu menos movimento: sem efeitos de entrada.
    // O autocarro no mapa continua a andar, porque é o que mostra o produto.
    if (reduceMotion || !('IntersectionObserver' in window)) {
        document.documentElement.classList.remove('js');
        return;
    }

    // O que deve aparecer com animação
    var selector = [
        '.hero__content',
        '.phone',
        '.section-header',
        '.grid > .card',
        '.stack > .card',
        '.plans > .plan',
        '.split__media',
        '.contact-card'
    ].join(',');

    // Ignora elementos que já estão dentro de outro bloco animado
    var elements = Array.prototype.filter.call(document.querySelectorAll(selector), function (el) {
        return !el.parentElement.closest(selector);
    });

    // Atraso escalonado entre irmãos (cards a aparecer um a seguir ao outro)
    var counters = new Map();
    elements.forEach(function (el) {
        var parent = el.parentElement;
        var index = counters.get(parent) || 0;
        counters.set(parent, index + 1);
        el.style.setProperty('--delay', Math.min(index, 5) * 0.12 + 's');
        el.classList.add('reveal');
    });

    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            entry.target.classList.add('is-visible');
            observer.unobserve(entry.target);
        });
    }, { threshold: 0.12, rootMargin: '0px 0px -6% 0px' });

    elements.forEach(function (el) { observer.observe(el); });
})();


/* =========================================================
   Funcionalidades da montra (telemóvel/tablet)
   A descrição de cada caixa não abre dentro dela (tapava o telemóvel):
   o texto da caixa tocada é copiado para a faixa .showcase__detail,
   que fica entre as caixas e o telemóvel. No computador a faixa está
   escondida pelo CSS e as caixas abrem como antes.
   ========================================================= */
(function () {
    var detail = document.querySelector('.showcase__detail');
    if (!detail) return;
    var text = detail.querySelector('.showcase__detail-text');
    var feats = document.querySelectorAll('.showcase__all .feat');

    function show(feat) {
        var desc = feat.querySelector('.feat__desc p');
        if (!desc) return;
        text.textContent = desc.textContent;
        detail.classList.add('is-open');
    }

    // Só fecha se nenhuma caixa continuar com o foco ou o rato por cima
    function hideLater() {
        setTimeout(function () {
            if (!document.querySelector('.showcase__all .feat:focus, .showcase__all .feat:hover')) {
                detail.classList.remove('is-open');
            }
        }, 0);
    }

    feats.forEach(function (feat) {
        feat.addEventListener('focus', function () { show(feat); });
        feat.addEventListener('mouseenter', function () { show(feat); });
        feat.addEventListener('blur', hideLater);
        feat.addEventListener('mouseleave', hideLater);
    });
})();

/* Logótipo da barra de cima: cada passagem do rato (ou foco pelo teclado, ou
   toque no telemóvel) faz a viagem dos 'ss' (style.css, 'ss em rota').
   A classe .ss-repete fica posta, por isso a viagem vai até ao fim mesmo que
   o rato saia logo; a passagem seguinte recomeça-a do início. */
(function () {
    var logo = document.querySelector('.logo--rota');
    if (!logo || typeof logo.getAnimations !== 'function') return;
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    function aCorrer() {
        return logo.getAnimations({ subtree: true }).some(function (a) {
            return a.playState === 'running';
        });
    }

    // forcar: recomeça mesmo a meio (toque); sem forcar, deixa acabar a que corre
    function repetir(forcar) {
        if (!logo.classList.contains('ss-repete')) {
            logo.classList.add('ss-repete');   // a primeira vez basta a classe
            return;
        }
        if (!forcar && aCorrer()) return;
        logo.getAnimations({ subtree: true }).forEach(function (a) {
            a.currentTime = 0;
            a.play();
        });
    }

    logo.addEventListener('pointerenter', function (e) {
        if (e.pointerType === 'mouse') repetir(false);
    });

    logo.addEventListener('focus', function () {
        if (logo.matches(':focus-visible')) repetir(false);
    });

    var toque = false;
    logo.addEventListener('pointerdown', function (e) {
        toque = e.pointerType === 'touch' || e.pointerType === 'pen';
    }, { passive: true });
    logo.addEventListener('click', function () {
        if (toque) repetir(true);
    });
})();

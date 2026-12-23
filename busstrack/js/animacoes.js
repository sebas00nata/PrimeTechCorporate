/* =========================================================
   BUSSTRACK - animacoes.js  (GSAP)

   Todas as animações do site, feitas com a biblioteca GSAP
   e os plugins ScrollTrigger, SplitText e DrawSVG
   (carregados no fim do index.html).

   ÍNDICE
   0. Arranque e funções de apoio
   1. Abertura da página (barra, texto do início e telemóvel)
   2. Início: montra do telemóvel com scroll (o texto cai, o
      telemóvel mostra 5 ecrãs da app, depois as 6 funcionalidades
      saem dele e por fim fica a frase final) + inclinação com o rato
   3. Barra de progresso do scroll e sombra da barra de navegação
   4. Cabeçalhos das secções (título palavra a palavra)
   5. Cards (aparecem em grupo, com o ícone a "saltar")
   6. Imagens (revelam-se como uma cortina e têm parallax)
   7. Planos (entram dos lados e o preço conta)
   8. Contactos
   9. Rodapé

   Quem tem "reduzir movimento" ligado no sistema não vê
   estas animações (o gsap.matchMedia trata disso).
   ========================================================= */

(function () {
    var root = document.documentElement;

    // Sem GSAP (por exemplo, sem internet): mostra a página normal
    if (!window.gsap || !window.ScrollTrigger) {
        root.classList.remove('anim-wait');
        return;
    }

    gsap.registerPlugin(ScrollTrigger, SplitText, DrawSVGPlugin);
    if (window.ScrollToPlugin) gsap.registerPlugin(ScrollToPlugin);
    if (window.ScrollSmoother) gsap.registerPlugin(ScrollSmoother);
    gsap.defaults({ ease: 'power3.out', duration: 0.8 });

    // Ecrãs 4K: o js/escala.js aumenta o CSS (BT_ESCALA = 2 num 3840x2160).
    // Os poucos tamanhos em px escritos aqui no JS crescem na mesma proporção.
    function escala() { return window.BT_ESCALA || 1; }
    function px(n) { return n * escala() + 'px'; }

    // No telemóvel, a barra do browser a aparecer/desaparecer não obriga
    // a recalcular tudo (evita saltos a meio do scroll)
    ScrollTrigger.config({ ignoreMobileResize: true });

    var heroSplit = null;     // título do início dividido em palavras e letras
    var showcaseTL = null;    // linha temporal da montra (ligada ao scroll)
    var introTL = null;       // linha temporal da abertura
    var warmShowcase = null;  // prepara a montra antes do primeiro scroll (ver showcase)
    var showcaseReset = null; // põe a montra no primeiro passo, sem animar (ver showcase)
    var showcaseST = null;    // ScrollTrigger que prende o início durante a montra
    var linkScrolling = false; // true enquanto um link do menu está a fazer scroll
    var linkReset = null;     // volta a pôr linkScrolling a false (depois de o scroll assentar)
    var showcaseParts = 6;    // em quantas partes iguais está dividido o scroll da montra
    var sparkState = sparkControl(); // partículas de luz: só se mexem quando se veem
    var loops = phoneLoops(); // animações sem fim do telemóvel (pausam quando não se veem)


    /* =====================================================
       0. FUNÇÕES DE APOIO
       ===================================================== */

    // Enquanto o GSAP anima, desliga as transições do CSS
    // (senão as duas lutam pelo mesmo "transform")
    function startAnim(targets) {
        gsap.utils.toArray(targets).forEach(function (el) {
            el.classList.add('is-animating');
        });
    }

    // No fim, devolve o elemento ao CSS: o hover volta a funcionar
    function endAnim(targets) {
        var els = gsap.utils.toArray(targets);
        gsap.set(els, { clearProps: 'transform,opacity,visibility' });
        els.forEach(function (el) { el.classList.remove('is-animating'); });
    }

    // Os títulos da montra entram letra a letra no computador. No telemóvel e no tablet
    // entram palavra a palavra e sem profundidade (3D): são ~5 vezes menos peças a mexer.
    var PALAVRAS = window.matchMedia('(pointer: coarse)').matches;
    function pecas(el) {
        var split = SplitText.create(el, { type: PALAVRAS ? 'words' : 'words,chars' });
        return PALAVRAS ? split.words : split.chars;
    }
    var INCLINA = PALAVRAS ? 0 : -80;      // inclinação de cada peça ao entrar
    function passo(letra) { return PALAVRAS ? letra * 4 : letra; }   // tempo entre peças

    // Divide um título em palavras, cada uma dentro de uma "máscara"
    // para parecer que sobe de dentro de uma linha invisível
    function splitWords(el) {
        var split = SplitText.create(el, {
            type: 'words',
            mask: 'words',
            wordsClass: 'split-word'
        });
        roomyMasks(split);
        return split;
    }

    // Máscaras um pouco mais altas, para não cortarem as letras com "perna" (g, p, ç...)
    function roomyMasks(split) {
        gsap.set(split.masks, { paddingBottom: '0.12em', marginBottom: '-0.12em' });
    }

    function isDesktop() {
        return window.matchMedia('(min-width: 1001px)').matches;
    }

    // O mapa do telemóvel tem animações que nunca acabam (autocarro a andar,
    // barra de progresso). Redesenhá-las a cada
    // frame quando ninguém as vê só gasta bateria, por isso ficam em pausa:
    //   - quando o telemóvel sai do ecrã;
    //   - durante a montra, enquanto o mapa está tapado pelos outros ecrãs.
    // (Quando a secção BussTrack tapa o início, o handoff() também as põe em pausa.)
    // São todas animações do CSS: a classe .loops-paused pára-as (style.css).
    function phoneLoops() {
        var phone = document.querySelector('.phone');
        var offscreen = false;
        var mapHidden = false;
        var paused = false;

        function apply() {
            var p = offscreen || mapHidden;
            if (!phone || p === paused) return;
            paused = p;
            phone.classList.toggle('loops-paused', p);
        }

        if (phone && 'IntersectionObserver' in window) {
            new IntersectionObserver(function (entries) {
                offscreen = !entries[0].isIntersecting;
                apply();
                sparkState.set('offscreen', offscreen);   // as partículas estão à volta do telemóvel
            }).observe(phone);
        }

        return {
            setMapHidden: function (hidden) {
                if (hidden === mapHidden) return;
                mapHidden = hidden;
                apply();
            }
        };
    }

    // Partículas de luz à volta do telemóvel (ver sparks): são 16 pontinhos com
    // animações sem fim. Ficam em pausa enquanto houver um motivo para isso:
    //   hidden   - a caixa das partículas está invisível (antes de a montra as
    //              acender e depois de o telemóvel sair);
    //   offscreen - o telemóvel saiu do ecrã;
    //   asleep   - a secção BussTrack tapou o início (handoff).
    // Assim, no topo da página (onde ainda não se veem) não gastam nada.
    function sparkControl() {
        var reasons = {};
        var paused = false;
        var dots = [];

        function sync() {
            var p = Object.keys(reasons).some(function (k) { return reasons[k]; });
            if (p === paused) return;
            paused = p;
            gsap.getTweensOf(dots).forEach(function (tw) { tw.paused(p); });
        }

        return {
            dots: dots,
            set: function (reason, on) { reasons[reason] = !!on; sync(); },
            // Uma partícula que acabou a volta só começa outra se não estiver em pausa
            isPaused: function () { return paused; }
        };
    }

    // Leva a página até "y" (em píxeis de scroll) de forma suave.
    // Com o ScrollSmoother, mexe diretamente na posição dele a cada imagem
    // (é a forma mais fiável); se rodares a roda do rato a meio, pára.
    var scrollTween = null;
    function scrollToY(y, duration, onDone, ease) {
        ease = ease || 'power2.inOut';   // curva do movimento (por omissão: começa e acaba devagar)
        var s = window.ScrollSmoother && ScrollSmoother.get();
        if (scrollTween) scrollTween.kill();

        if (s) {
            var pos = { y: s.scrollTop() };
            scrollTween = gsap.to(pos, {
                y: y,
                duration: duration,
                ease: ease,
                // Com o dedo não há scroll suave (smoothTouch: false): o scroll normal do
                // browser faz o mesmo sem recalcular a página inteira a cada imagem
                onUpdate: s.smooth() ? function () { s.scrollTop(pos.y); } : function () { window.scrollTo(0, pos.y); },
                onComplete: onDone,
                onInterrupt: onDone
            });
        } else if (window.ScrollToPlugin) {
            scrollTween = gsap.to(window, {
                scrollTo: { y: y, autoKill: true },
                duration: duration,
                ease: ease,
                onComplete: onDone,
                onInterrupt: onDone
            });
        } else {
            window.scrollTo(0, y);
            if (onDone) onDone();
        }
    }

    var touchStepping = false; // true enquanto a montra avança um passo com o dedo (telemóvel)
    var touchLocked = false;   // true quando, no telemóvel, a montra só muda com deslizes (não pelo scroll)

    // Quem usa a roda do rato ou o dedo "ganha" ao scroll automático
    // (menos quando é a própria montra a avançar um passo no telemóvel)
    ['wheel', 'touchstart'].forEach(function (type) {
        window.addEventListener(type, function () {
            if (touchStepping) return;
            if (scrollTween && scrollTween.isActive()) scrollTween.kill();
        }, { passive: true });
    });

    // Posição de scroll para pôr uma secção logo abaixo da barra de navegação
    function sectionY(section) {
        var navbar = document.querySelector('.navbar');
        var navH = navbar ? navbar.offsetHeight : 0;
        var s = window.ScrollSmoother && ScrollSmoother.get();
        if (s) return s.offset(section, 'top ' + navH + 'px');
        return section.getBoundingClientRect().top + window.scrollY - navH;
    }

    // Links do menu (#secção): scroll suave feito pelo GSAP.
    // O "scroll-behavior: smooth" do CSS fica desligado (ver style.css, secção 13)
    // porque lutava com o encaixe da montra e deixava o scroll aos solavancos.
    function smoothLinks() {
        if (!window.ScrollToPlugin && !window.ScrollSmoother) return;
        root.classList.add('gsap-scroll');

        document.addEventListener('click', function (e) {
            var link = e.target.closest('a[href^="#"]');
            if (!link) return;

            var id = link.getAttribute('href');
            var section = id.length > 1 ? document.querySelector(id) : null;
            if (!section) return;

            e.preventDefault();
            if (history.pushState) history.pushState(null, '', id);

            var y = id === '#inicio' ? 0 : sectionY(section);
            var s = window.ScrollSmoother && ScrollSmoother.get();
            var now = s ? s.scrollTop() : window.scrollY;

            // "Início" (no menu, no logótipo ou nos pontos): salta para o topo e
            // a abertura recomeça, em vez de a montra andar toda para trás
            if (id === '#inicio' && now > 2 && showcaseReset) {
                voltarAoInicio(true);
                return;
            }

            // Durante este scroll, a montra do início anda mais depressa.
            // Mais longe = um pouco mais de tempo, mas nunca mais de 1,6 s.
            linkScrolling = true;
            if (linkReset) linkReset.kill();
            scrollToY(y, gsap.utils.clamp(0.6, 1.6, Math.abs(y - now) / 2500), function () {
                // O ScrollSmoother ainda leva ~1 s a chegar ao destino depois disto:
                // a montra continua rápida até lá (senão o link "Funcionalidades"
                // ficava vários segundos à espera que a montra chegasse à etapa)
                linkReset = gsap.delayedCall(1.1, function () { linkScrolling = false; });
            });
        });
    }


    // Volta ao início "do zero": a página apaga-se num instante, salta para o
    // topo e a montra fica no primeiro passo, sem andar para trás ecrã a ecrã.
    //   repetirAbertura = true  -> link "Início": a abertura do início recomeça;
    //   repetirAbertura = false -> scroll para cima: o início reaparece já pronto.
    var aVoltar = false;
    function voltarAoInicio(repetirAbertura) {
        if (aVoltar || !showcaseReset) return;
        aVoltar = true;
        if (scrollTween) scrollTween.kill();
        if (linkReset) linkReset.kill();
        linkScrolling = false;

        var content = document.getElementById('smooth-content') || document.querySelector('main');
        gsap.to(content, {
            autoAlpha: 0,
            duration: repetirAbertura ? 0.22 : 0.16,
            ease: 'power1.in',
            overwrite: true,
            onComplete: function () {
                var s = window.ScrollSmoother && ScrollSmoother.get();
                if (s) s.scrollTo(0, false); else window.scrollTo(0, 0);
                showcaseReset();
                ScrollTrigger.update();
                if (introTL) introTL.progress(1);   // uma abertura antiga a meio acaba já
                if (repetirAbertura) {
                    replayIntro();                  // põe já o início escondido, pronto a entrar
                    gsap.set(content, { clearProps: 'opacity,visibility' });
                } else {
                    gsap.to(content, { autoAlpha: 1, duration: 0.3, ease: 'power1.out', clearProps: 'opacity,visibility' });
                }
                // O scroll do salto (e a inércia da roda) já não conta como "subir"
                gsap.delayedCall(0.35, function () { aVoltar = false; });
            }
        });
    }

    // A entrada do início outra vez (a mesma da abertura, sem a barra de cima,
    // que nunca saiu do sítio)
    function replayIntro() {
        var split = heroSplit;
        if (split) gsap.set(split.masks, { overflow: 'hidden' });

        var tl = introTL = gsap.timeline({
            defaults: { ease: 'power3.out', duration: 0.8 },
            onComplete: function () {
                if (split) gsap.set(split.masks, { overflow: 'visible' });
                introTL = null;
                this.kill();
            }
        });

        tl.from('.hero .badge', { y: 16, scale: 0.9, autoAlpha: 0, duration: 0.5 }, 0.05);
        if (split) tl.from(split.words, { yPercent: 110, duration: 0.9, stagger: 0.045, ease: 'power4.out' }, 0.15);
        tl.from('.hero__content > p', { y: 20, autoAlpha: 0 }, '-=0.55')
          .from('.hero__buttons .btn', { y: 20, autoAlpha: 0, stagger: 0.1 }, '-=0.6')
          .from('.hero__features li', { x: -12, autoAlpha: 0, stagger: 0.08, duration: 0.5 }, '-=0.5');

        tl.from('.phone', {
            y: 90, rotationX: 18, rotationY: -14, transformPerspective: 1000,
            autoAlpha: 0, duration: 1.2
        }, 0.2);
        tl.from('.phone__streets path', { autoAlpha: 0, duration: 0.4, stagger: { each: 0.03, from: 'random' } }, 0.8);

        var maskPath = document.querySelector('#route-mask path');
        tl.addLabel('route', 1.1);
        if (maskPath) tl.fromTo(maskPath, { drawSVG: '0%' }, { drawSVG: '100%', duration: 1.4, ease: 'power2.inOut' }, 'route');
        tl.from('.phone__stop', { scale: 0, transformOrigin: '50% 50%', duration: 0.5, ease: 'back.out(3)', stagger: 0.4 }, 'route+=0.55')
          .from('.phone__label', { y: 8, autoAlpha: 0, duration: 0.5 }, 'route+=1.4')
          .from('.phone__bus', { autoAlpha: 0, duration: 0.6 }, 'route+=1.3')
          .from('.phone__info', { y: 40, autoAlpha: 0, duration: 0.7 }, 'route+=0.9');
    }


    // Só arranca quando a fonte Inter estiver carregada
    // (no máximo 700 ms), para as palavras ficarem no sítio certo
    var fontsReady = document.fonts && document.fonts.ready
        ? Promise.race([document.fonts.ready, new Promise(function (r) { setTimeout(r, 700); })])
        : Promise.resolve();

    fontsReady.then(function () {
        // Movimento reduzido: só garante que a página aparece.
        // (Não se usa gsap.matchMedia de propósito: ao recalcular o scroll,
        // o ScrollTrigger voltava a pôr a abertura a correr por cima da montra.)
        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
            root.classList.remove('anim-wait');
            // Vídeo de fundo parado (fica a imagem de capa)
            document.querySelectorAll('.about__bg video').forEach(function (v) {
                v.removeAttribute('autoplay');
                v.pause();
            });
            restoreScroll();
            return;
        }

        // Sem movimento reduzido: tudo animado
        (function () {
            smoothScroll();       // tem de ser o primeiro (antes de qualquer ScrollTrigger)
            smoothLinks();
            intro();
            showcase();
            handoff();
            sideDots();
            keyboardNav();
            scrollProgress();

            // As secções de baixo ainda não se veem: preparam-se uma de cada vez, com uma
            // pausa entre elas, para a abertura não ficar presa à espera de todas.
            // Se a página abre já a meio (link com #, recarregar, mudar de idioma) ou se
            // a pessoa mexe antes de acabarem, prepara-se logo o que falta.
            var resto = [aboutSection, sectionHeaders, cards, images, stepsIntro, plans, contact, footer];
            var gestos = ['wheel', 'touchstart', 'keydown', 'pointerdown'];
            function tudo() {
                gestos.forEach(function (g) { window.removeEventListener(g, tudo, true); });
                while (resto.length) resto.shift()();
            }
            function proxima() {
                if (!resto.length) return;
                resto.shift()();
                if (resto.length) setTimeout(proxima, 30);
                else tudo();
            }
            var aMeio = window.scrollY > 0 || location.hash.length > 1;
            try { aMeio = aMeio || !!sessionStorage.getItem('bt-scroll'); } catch (e) { /* sem sessionStorage */ }
            if (aMeio) tudo();
            else {
                gestos.forEach(function (g) { window.addEventListener(g, tudo, { capture: true, passive: true }); });
                setTimeout(proxima, 60);
            }
            restoreScroll();
        })();
    });


    // Depois de mudar de idioma a página recarrega: volta ao sítio onde estavas
    // (o js/idioma.js guarda a posição antes de recarregar)
    function restoreScroll() {
        var y = null;
        try {
            y = sessionStorage.getItem('bt-scroll');
            sessionStorage.removeItem('bt-scroll');
        } catch (e) { /* sem sessionStorage */ }
        if (!y) return;
        y = Math.min(Number(y) || 0, ScrollTrigger.maxScroll(window));
        var s = window.ScrollSmoother && ScrollSmoother.get();
        if (s) s.scrollTop(y); else window.scrollTo(0, y);
        ScrollTrigger.update();
    }


    /* =====================================================
       1. ABERTURA DA PÁGINA
       A barra de navegação desce, o título sobe palavra a
       palavra, o telemóvel entra em 3D e o mapa "desenha-se":
       ruas -> percurso -> paragens -> autocarro -> cartão.
       ===================================================== */
    function intro() {
        // Título dividido em palavras (para a entrada) e letras (para caírem com o scroll)
        var title = document.querySelector('.hero h1');
        var split = title ? SplitText.create(title, {
            type: 'words,chars',
            mask: 'words',
            wordsClass: 'split-word'
        }) : null;
        heroSplit = split;
        if (split) roomyMasks(split);

        // Máscara para desenhar o percurso sem estragar o tracejado animado:
        // uma cópia do percurso, branca, que vai crescendo por cima
        var route = document.querySelector('.phone__route');
        var maskPath = null;
        if (route) {
            var svgNS = 'http://www.w3.org/2000/svg';
            var svg = route.ownerSVGElement;
            var defs = svg.querySelector('defs') || svg.insertBefore(document.createElementNS(svgNS, 'defs'), svg.firstChild);
            var mask = document.createElementNS(svgNS, 'mask');
            mask.setAttribute('id', 'route-mask');
            mask.setAttribute('maskUnits', 'userSpaceOnUse');
            mask.setAttribute('x', '0');
            mask.setAttribute('y', '0');
            mask.setAttribute('width', '300');
            mask.setAttribute('height', '400');
            maskPath = document.createElementNS(svgNS, 'path');
            maskPath.setAttribute('d', route.getAttribute('d'));
            maskPath.setAttribute('fill', 'none');
            maskPath.setAttribute('stroke', '#fff');
            maskPath.setAttribute('stroke-width', '10');
            maskPath.setAttribute('stroke-linecap', 'round');
            mask.appendChild(maskPath);
            defs.appendChild(mask);
            route.setAttribute('mask', 'url(#route-mask)');
        }

        // (os pontos laterais não entram aqui: só aparecem depois da montra, ver sideDots)
        var uiTargets = '.logo, .nav a, .nav-tools, .menu-toggle, .hero__buttons .btn';
        startAnim(uiTargets);

        var tl = introTL = gsap.timeline({
            defaults: { ease: 'power3.out', duration: 0.8 },
            onComplete: function () {
                endAnim(uiTargets);
                // As máscaras deixam de cortar: as letras podem cair para fora delas
                if (split) gsap.set(split.masks, { overflow: 'visible' });
                phoneTilt();                    // só depois da entrada é que o rato mexe no telemóvel
                // A abertura já não é precisa: é apagada para nunca voltar a correr
                // por cima da montra (o texto fica no estado final)
                introTL = null;
                this.kill();
                // Com a página parada, prepara já a montra (assim o primeiro scroll não engasga)
                if (warmShowcase) {
                    if (window.requestIdleCallback) requestIdleCallback(warmShowcase, { timeout: 1200 });
                    else setTimeout(warmShowcase, 200);
                }
            }
        });

        // Barra de navegação
        tl.from('.logo', { x: -24, autoAlpha: 0, duration: 0.6 }, 0)
          .from('.nav a', { y: -12, autoAlpha: 0, stagger: 0.05, duration: 0.5 }, 0.1)
          .from('.nav-tools', { y: -12, autoAlpha: 0, duration: 0.5 }, 0.4)
          .from('.menu-toggle', { scale: 0.8, autoAlpha: 0, duration: 0.4 }, 0.1);

        // Texto do início
        tl.from('.hero .badge', { y: 16, scale: 0.9, autoAlpha: 0, duration: 0.5 }, 0.2);
        if (split) {
            tl.from(split.words, { yPercent: 110, duration: 0.9, stagger: 0.045, ease: 'power4.out' }, 0.3);
        }
        tl.from('.hero__content > p', { y: 20, autoAlpha: 0 }, '-=0.55')
          .from('.hero__buttons .btn', { y: 20, autoAlpha: 0, stagger: 0.1 }, '-=0.6')
          .from('.hero__features li', { x: -12, autoAlpha: 0, stagger: 0.08, duration: 0.5 }, '-=0.5');

        // Telemóvel: entra a rodar em 3D
        tl.from('.phone', {
            y: 90,
            rotationX: 18,
            rotationY: -14,
            transformPerspective: 1000,
            autoAlpha: 0,
            duration: 1.2
        }, 0.35);

        // Mapa: ruas aparecem em ordem aleatória
        tl.from('.phone__streets path', {
            autoAlpha: 0,
            duration: 0.4,
            stagger: { each: 0.03, from: 'random' }
        }, 1.0);

        // Percurso desenha-se de baixo para cima e as paragens
        // acendem quando a linha chega até elas
        if (maskPath) {
            tl.addLabel('route', 1.3)
              .fromTo(maskPath, { drawSVG: '0%' }, { drawSVG: '100%', duration: 1.4, ease: 'power2.inOut' }, 'route');
        } else {
            tl.addLabel('route', 1.3);
        }
        tl.from('.phone__stop', {
            scale: 0,
            transformOrigin: '50% 50%',
            duration: 0.5,
            ease: 'back.out(3)',
            stagger: 0.4
        }, 'route+=0.55')
          .from('.phone__label', { y: 8, autoAlpha: 0, duration: 0.5 }, 'route+=1.4')
          .from('.phone__bus', { autoAlpha: 0, duration: 0.6 }, 'route+=1.3')
          .from('.phone__info', { y: 40, autoAlpha: 0, duration: 0.7 }, 'route+=0.9');

        // Os estados iniciais já estão aplicados: pode mostrar a página
        root.classList.remove('anim-wait');

    }


    /* =====================================================
       2. INÍCIO: MONTRA DO TELEMÓVEL
       O início fica preso no ecrã enquanto fazes scroll:
         1) as letras do título caem e o resto do texto vai atrás;
         2) o telemóvel viaja para o centro, a rodar em 3D;
         3) os ecrãs da app vão trocando (mapa -> paragens ->
            chegada -> alertas -> perfil), com o texto de cada
            funcionalidade ao lado, letra a letra a descer;
         4) "Tudo o que precisas numa só app": o telemóvel volta ao
            mapa e as 6 funcionalidades saem de dentro dele (3 de cada
            lado). A descrição de cada uma abre ao passar o rato;
         5) as caixas voltam para dentro, o telemóvel sai e fica a frase final.
       O scroll controla tudo (scrub), por isso também anda para trás.
       ===================================================== */
    var ACCENT = '#38bdf8';
    var SOFT = '#94a3b8';

    // Posição de um elemento dentro de outro, sem contar com transformações
    function offsetIn(el, ancestor) {
        var x = 0, y = 0;
        while (el && el !== ancestor) {
            x += el.offsetLeft;
            y += el.offsetTop;
            el = el.offsetParent;
        }
        return { x: x, y: y };
    }

    function showcase() {
        var hero = document.querySelector('.hero');
        var wrap = document.querySelector('.phone-wrap');
        var navbar = document.querySelector('.navbar');
        var captions = gsap.utils.toArray('.showcase__caption');
        var screens = gsap.utils.toArray('.phone .screen');
        if (!hero || !wrap || !navbar || captions.length !== 5 || screens.length !== 4) return;

        root.classList.add('has-showcase');

        // ---- Luzes e efeitos à volta do telemóvel (criados aqui, só decorativos) ----
        //  - glow: luz grande atrás do telemóvel, muda de cor em cada ecrã
        //  - ring: anel de luz que se expande quando o ecrã muda
        //  - particles: pontinhos de luz a subir
        //  - glare/sweep: reflexo de vidro e flash que varre o ecrã
        var fx = document.createElement('div');
        fx.className = 'phone-fx';
        fx.setAttribute('aria-hidden', 'true');
        fx.innerHTML = '<span class="phone-fx__glow"><span class="phone-fx__tint"></span><span class="phone-fx__tint phone-fx__tint--warm"></span></span>' +
            '<span class="phone-fx__ring"></span><span class="phone-fx__particles"></span>';
        wrap.insertBefore(fx, wrap.firstChild);

        var glow = fx.querySelector('.phone-fx__glow');
        var warm = fx.querySelector('.phone-fx__tint--warm');   // luz amarela (alertas e premium)
        var ring = fx.querySelector('.phone-fx__ring');
        var sparkBox = fx.querySelector('.phone-fx__particles');

        var phoneEl = wrap.querySelector('.phone');
        var glare = document.createElement('span');
        glare.className = 'phone__glare';
        var sweep = document.createElement('span');
        sweep.className = 'phone__sweep';
        phoneEl.appendChild(glare);
        phoneEl.appendChild(sweep);

        // Luz quente (0 = azul, 1 = amarela) em cada ecrã: mapa, paragens, chegada, alertas, premium
        var WARM = [0, 0, 0, 1, 1];
        gsap.set(glow, { opacity: 0.45, scale: 0.85 });
        gsap.set(ring, { autoAlpha: 0, scale: 0.7 });
        gsap.set(sweep, { xPercent: -130 });
        gsap.set(sparkBox, { autoAlpha: 0 });
        sparkState.set('hidden', true);   // só acendem com a montra (ver o onUpdate da linha temporal)
        sparks(sparkBox, 16);

        var map = document.querySelector('.phone__map');
        var info = document.querySelector('.phone__info');
        var tabBar = document.querySelector('.phone__tabs');
        var tabs = gsap.utils.toArray('.phone__tab');
        var indicator = document.querySelector('.phone__tab-indicator');
        var stepsBox = document.querySelector('.showcase__steps');
        var steps = gsap.utils.toArray('.showcase__steps li');
        var stepsBar = document.querySelector('.showcase__bar span');
        var capBox = document.querySelector('.showcase__captions');
        var allBox = document.querySelector('.showcase__all');
        var allHead = document.querySelector('.showcase__all-head');
        var feats = gsap.utils.toArray('.showcase__all .feat');
        // Os botões mexem-se pela caixa (.hero__buttons) para não estragar o hover deles
        var heroText = gsap.utils.toArray('.hero .badge, .hero__content > p, .hero__buttons, .hero__features li');

        // Para onde vai o telemóvel (calculado de novo sempre que o ecrã muda de tamanho)
        function target() {
            var visH = window.innerHeight - navbar.offsetHeight;
            var pos = offsetIn(wrap, hero);
            var w = wrap.offsetWidth;
            var h = wrap.offsetHeight;
            var cx = hero.clientWidth / 2 - (pos.x + w / 2);

            if (isDesktop()) {
                // Computador: centro do ecrã
                var s = Math.min(1.05, (visH - 48) / h);
                return { x: cx, y: visH / 2 - (pos.y + h / 2), s: s };
            }

            // Tablet/telemóvel: por baixo dos textos, encolhido para caber
            var capBottom = offsetIn(capBox, hero).y + capBox.offsetHeight;
            var sm = Math.min(0.95, (visH - capBottom - 24) / h);
            return { x: cx, y: capBottom + 14 + (h * sm) / 2 - (pos.y + h / 2), s: sm };
        }

        // Na etapa das funcionalidades (tablet/telemóvel) as caixas ocupam mais altura
        // que os textos: o telemóvel desce e encolhe um pouco mais para não ficar tapado
        function targetAll() {
            if (isDesktop() || !allBox) return target();
            var visH = window.innerHeight - navbar.offsetHeight;
            var pos = offsetIn(wrap, hero);
            var h = wrap.offsetHeight;
            var allBottom = offsetIn(allBox, hero).y + allBox.offsetHeight;
            var sm = Math.max(0.4, Math.min(0.95, (visH - allBottom - 24) / h));
            return { x: target().x, y: allBottom + 14 + (h * sm) / 2 - (pos.y + h / 2), s: sm };
        }

        // De que lado do telemóvel está cada caixa (-1 esquerda, 1 direita)
        function featSide(el) {
            return el.closest('.showcase__feats--right') ? 1 : -1;
        }

        // ---- Estados iniciais (tudo o que só aparece com o scroll) ----
        var capSplits = captions.map(function (c) {
            return pecas(c.querySelector('.showcase__title'));
        });
        captions.forEach(function (c, i) {
            gsap.set([c.querySelector('.showcase__num'), c.querySelector('.showcase__text')], { autoAlpha: 0 });
            // A perspetiva está no CSS (em cada palavra): assim as letras paradas
            // ficam em 2D e o browser não guarda ~100 camadas 3D o tempo todo
            gsap.set(capSplits[i], { autoAlpha: 0 });
        });

        gsap.set(wrap, { transformPerspective: 1200 });
        gsap.set(indicator, { xPercent: 200 });                 // separador "Mapa"
        gsap.set(tabs, { color: function (k) { return k === 2 ? ACCENT : SOFT; } });
        // Passo ativo: a variável --on vai de 0 a 1 e o CSS mistura as duas cores
        // do tema (assim a lista acompanha o modo noturno / claro)
        gsap.set(steps, { '--on': 0 });

        // Detalhes de cada ecrã que aparecem depois de ele entrar
        var home = screens[0], line = screens[1], alerts = screens[2], profile = screens[3];
        var homeItems = home.querySelectorAll('.screen__top, .app-search, .app-label, .app-card, .app-row');
        var lineRing = line.querySelector('.eta__progress');
        var lineNum = line.querySelector('.eta__num');
        var lineStops = line.querySelectorAll('.timeline li');
        var lineBus = line.querySelector('.timeline__bus');
        var alertPush = alerts.querySelector('.push');
        var alertItems = alerts.querySelectorAll('.screen__top, .app-row');
        var toggles = alerts.querySelectorAll('.toggle');
        var knobs = alerts.querySelectorAll('.toggle span');
        var profAvatar = profile.querySelector('.profile__avatar');
        var profItems = profile.querySelectorAll('.profile .screen__title, .premium-badge, .app-label, .app-row, .perks li');
        var stars = profile.querySelectorAll('.app-star');

        gsap.set(homeItems, { autoAlpha: 0, x: 26 });
        gsap.set(lineRing, { drawSVG: '0%' });
        // O autocarro da linha começa junto à 2.ª paragem
        function stopY(i) { return lineStops[i].offsetTop + lineStops[i].offsetHeight / 2 - 11.5; }
        gsap.set(lineBus, { y: stopY(1) });
        gsap.set(alertPush, { yPercent: -170, autoAlpha: 0 });
        gsap.set(alertItems, { autoAlpha: 0, x: 26 });
        gsap.set(profAvatar, { scale: 0.5, autoAlpha: 0 });
        gsap.set(profItems, { autoAlpha: 0, y: 14 });
        gsap.set(stars, { scale: 0, rotation: -120, transformOrigin: '50% 50%' });

        // ---- Linha temporal da montra ----
        // Fica em pausa: quem a faz andar é o scroll (ver "Passos" no fim desta função)
        var tl = gsap.timeline({
            paused: true,
            defaults: { ease: 'power2.inOut', duration: 1 }
        });
        showcaseTL = tl;

        // Entre a saída do mapa (2.7) e o regresso dele (11.35) o mapa está tapado:
        // as animações dele ficam em pausa.
        // As partículas só se veem depois de acenderem (0.6) e até o telemóvel
        // sair de vez (14.6): fora disso também ficam em pausa.
        tl.eventCallback('onUpdate', function () {
            var now = tl.time();
            loops.setMapHidden(now > 2.75 && now < 11.3);
            sparkState.set('hidden', now <= 0.6 || now >= 14.6);
        });

        tl.addLabel('inicio', 0);

        // 1) As letras do título caem, cada uma para o seu lado
        if (heroSplit) {
            tl.to(PALAVRAS ? heroSplit.masks : heroSplit.chars, {
                y: function () { return window.innerHeight * gsap.utils.random(0.55, 1.1); },
                rotation: function () { return gsap.utils.random(-75, 75); },
                autoAlpha: 0,
                ease: 'power2.in',
                duration: 0.9,
                stagger: { each: passo(0.006), from: 'random' }
            }, 0);
        }
        // ...e o resto do texto vai atrás
        tl.to(heroText, {
            y: function (i) { return window.innerHeight * (0.45 + i * 0.04); },
            autoAlpha: 0,
            ease: 'power2.in',
            duration: 0.8,
            stagger: 0.04
        }, 0.08);

        // 2) O telemóvel viaja para o centro, a rodar em 3D
        tl.fromTo(wrap, { x: 0, y: 0, scale: 1 }, {
            x: function () { return target().x; },
            y: function () { return target().y; },
            scale: function () { return target().s; },
            duration: 1.25,
            immediateRender: false
        }, 0.15)
          .to(wrap, {
              keyframes: { rotationY: [0, -18, 0], rotationX: [0, 8, 0], easeEach: 'sine.inOut' },
              duration: 1.25,
              ease: 'none'
          }, 0.15);

        // Aparece a barra de separadores e o cartão do mapa sobe para lhe dar espaço
        tl.fromTo(info, { y: 0 }, { y: -58, duration: 0.5, immediateRender: false }, 0.9)
          .fromTo(tabBar, { yPercent: 100, autoAlpha: 0 }, { yPercent: 0, autoAlpha: 1, duration: 0.5, immediateRender: false }, 0.9)
          .fromTo(stepsBox, { x: 30, autoAlpha: 0 }, { x: 0, autoAlpha: 1, duration: 0.6, immediateRender: false }, 1.0);

        // A luz acende por trás do telemóvel enquanto ele chega ao centro,
        // com um anel e um flash de "boas-vindas", e as partículas aparecem
        tl.to(glow, { opacity: 1, scale: 1, duration: 1.2, ease: 'sine.inOut' }, 0.15)
          .to(sparkBox, { autoAlpha: 1, duration: 0.8 }, 0.6)
          .to(ring, {
              keyframes: { autoAlpha: [0, 0.85, 0], scale: [0.7, 1.3, 1.9], easeEach: 'none' },
              duration: 0.95,
              ease: 'power2.out'
          }, 1.1)
          .fromTo(sweep, { xPercent: -130 }, { xPercent: 130, duration: 0.75, ease: 'power2.inOut', immediateRender: false }, 1.1);

        // Texto de uma funcionalidade: as letras descem até ao sítio
        function captionIn(i, at) {
            var c = captions[i];
            tl.fromTo(c.querySelector('.showcase__num'), { y: -24, autoAlpha: 0 },
                { y: 0, autoAlpha: 1, duration: 0.4, ease: 'power3.out', immediateRender: false }, at)
              .fromTo(capSplits[i], { y: -70, rotationX: INCLINA, autoAlpha: 0 },
                { y: 0, rotationX: 0, autoAlpha: 1, duration: 0.55, ease: 'power3.out', stagger: passo(0.018), immediateRender: false }, at + 0.05)
              .fromTo(c.querySelector('.showcase__text'), { y: -20, autoAlpha: 0 },
                { y: 0, autoAlpha: 1, duration: 0.5, ease: 'power3.out', immediateRender: false }, at + 0.3)
              .to(steps, {
                  '--on': function (k) { return k === i ? 1 : 0; },
                  duration: 0.4
              }, at)
              .to(stepsBar, { scaleY: (i + 1) / 5, duration: 0.6 }, at);
        }

        // ...e depois as letras continuam a descer e desaparecem
        function captionOut(i, at) {
            var c = captions[i];
            tl.to(c.querySelector('.showcase__num'), { y: 30, autoAlpha: 0, duration: 0.35, ease: 'power2.in' }, at)
              .to(capSplits[i], {
                  y: 60,
                  rotation: function () { return gsap.utils.random(-25, 25); },
                  autoAlpha: 0,
                  duration: 0.45,
                  ease: 'power2.in',
                  stagger: { each: passo(0.01), from: 'random' }
              }, at)
              .to(c.querySelector('.showcase__text'), { y: 30, autoAlpha: 0, duration: 0.4, ease: 'power2.in' }, at + 0.05);
        }

        // Troca de ecrã dentro do telemóvel (+ luz muda de cor, anel e flash)
        function swap(outEls, inEl, tabIndex, at, glowIndex) {
            tl.to(warm, { opacity: WARM[glowIndex], duration: 0.6, ease: 'sine.inOut' }, at + 0.2)
              .to(glow, { scale: 1.08, duration: 0.6, ease: 'sine.inOut' }, at + 0.2)
              .to(glow, { scale: 1, duration: 0.6, ease: 'sine.inOut' }, at + 0.8)
              .to(ring, {
                  keyframes: { autoAlpha: [0, 0.85, 0], scale: [0.7, 1.3, 1.9], easeEach: 'none' },
                  duration: 0.95,
                  ease: 'power2.out'
              }, at + 0.3)
              .fromTo(sweep, { xPercent: -130 }, { xPercent: 130, duration: 0.75, ease: 'power2.inOut', immediateRender: false }, at + 0.28);

            tl.to(outEls, { autoAlpha: 0, yPercent: -6, scale: 0.96, duration: 0.5, ease: 'power2.in' }, at)
              .fromTo(inEl, { autoAlpha: 0, yPercent: 8, scale: 1.04 },
                { autoAlpha: 1, yPercent: 0, scale: 1, duration: 0.6, ease: 'power3.out', immediateRender: false }, at + 0.35)
              .to(indicator, { xPercent: tabIndex * 100, duration: 0.6, ease: 'power3.inOut' }, at + 0.2)
              .to(tabs, { color: function (k) { return k === tabIndex ? ACCENT : SOFT; }, duration: 0.4 }, at + 0.35)
              .to(wrap, { keyframes: { rotationY: [0, 7, 0], easeEach: 'sine.inOut' }, duration: 1, ease: 'none' }, at);
        }

        // Ecrã 1: mapa
        captionIn(0, 1.0);
        tl.addLabel('mapa', 1.8);

        // Ecrã 2: paragens perto de ti
        var t = 2.2;
        captionOut(0, t);
        swap([map, info], home, 0, t, 1);
        captionIn(1, t + 0.45);
        tl.to(homeItems, { autoAlpha: 1, x: 0, duration: 0.45, ease: 'power3.out', stagger: 0.06 }, t + 0.5);
        tl.addLabel('paragens', t + 1.8);

        // Ecrã 3: previsão de chegada (anel enche, minutos descem, autocarro anda)
        t = 4.4;
        captionOut(1, t);
        swap(home, line, 1, t, 2);
        captionIn(2, t + 0.45);
        var count = { v: 6 };
        tl.to(lineRing, { drawSVG: '0% 72%', duration: 1.2 }, t + 0.5)
          .to(count, {
              v: 2,
              duration: 1.3,
              ease: 'none',
              onUpdate: function () { lineNum.textContent = Math.ceil(count.v - 0.001); }
          }, t + 0.5)
          .to(lineBus, { y: function () { return stopY(1) + (stopY(2) - stopY(1)) * 0.8; }, duration: 1.3, ease: 'none' }, t + 0.5);
        tl.addLabel('chegada', t + 1.8);

        // Ecrã 4: alertas (a notificação cai do topo e os interruptores ligam-se)
        t = 6.6;
        captionOut(2, t);
        swap(line, alerts, 3, t, 3);
        captionIn(3, t + 0.45);
        tl.to(alertItems, { autoAlpha: 1, x: 0, duration: 0.45, ease: 'power3.out', stagger: 0.07 }, t + 0.45)
          .to(alertPush, { yPercent: 0, autoAlpha: 1, duration: 0.6, ease: 'back.out(1.6)' }, t + 0.7)
          .to(knobs, { x: 14, duration: 0.3, stagger: 0.15 }, t + 1.0)
          .to(toggles, { backgroundColor: ACCENT, duration: 0.3, stagger: 0.15 }, t + 1.0);
        tl.addLabel('alertas', t + 1.8);

        // Ecrã 5: perfil, favoritos e Premium (as estrelas acendem)
        t = 8.8;
        captionOut(3, t);
        swap(alerts, profile, 4, t, 4);
        captionIn(4, t + 0.45);
        tl.to(profAvatar, { scale: 1, autoAlpha: 1, duration: 0.5, ease: 'back.out(2)' }, t + 0.45)
          .to(profItems, { autoAlpha: 1, y: 0, duration: 0.4, ease: 'power3.out', stagger: 0.06 }, t + 0.6)
          .to(stars, { scale: 1, rotation: 0, duration: 0.5, ease: 'back.out(3)', stagger: 0.12 }, t + 0.95);
        tl.addLabel('premium', t + 1.8);

        // 3) "Tudo o que precisas numa só app": o telemóvel volta ao mapa
        //    e as 6 funcionalidades saem de dentro dele, 3 para cada lado
        t = 11.0;
        captionOut(4, t);
        tl.to(stepsBox, { x: 30, autoAlpha: 0, duration: 0.45, ease: 'power2.in' }, t);
        swap(profile, [map, info], 2, t, 0);

        if (allBox) {
            gsap.set(allHead, { autoAlpha: 0 });
            gsap.set(feats, { autoAlpha: 0 });

            // Tablet/telemóvel: o telemóvel desce para dar lugar às caixas
            tl.to(wrap, {
                x: function () { return targetAll().x; },
                y: function () { return targetAll().y; },
                scale: function () { return targetAll().s; },
                duration: 0.8
            }, t + 0.2);

            tl.fromTo(allBox, { autoAlpha: 0 }, { autoAlpha: 1, duration: 0.01, immediateRender: false }, t + 0.4)
              .fromTo(allHead, { y: -20, autoAlpha: 0 },
                { y: 0, autoAlpha: 1, duration: 0.5, ease: 'power3.out', immediateRender: false }, t + 0.45)
              // As caixas saem de trás do telemóvel e afastam-se para o seu lado
              .fromTo(feats, {
                  x: function (i, el) { return isDesktop() ? -featSide(el) * 130 : 0; },
                  y: function () { return isDesktop() ? 0 : 16; },
                  scale: 0.85,
                  autoAlpha: 0
              }, {
                  x: 0, y: 0, scale: 1, autoAlpha: 1,
                  duration: 0.6, ease: 'power3.out', stagger: 0.08, immediateRender: false
              }, t + 0.55);
        }
        tl.addLabel('tudo', t + 1.5);

        // 4) As caixas voltam para dentro do telemóvel...
        t = 13.0;
        if (allBox) {
            tl.to(feats, {
                x: function (i, el) { return isDesktop() ? -featSide(el) * 80 : 0; },
                y: function () { return isDesktop() ? 0 : -10; },
                scale: 0.9,
                autoAlpha: 0,
                duration: 0.4,
                ease: 'power2.in',
                stagger: 0.03
            }, t)
              .to(allHead, { y: -20, autoAlpha: 0, duration: 0.4, ease: 'power2.in' }, t)
              .to(allBox, { autoAlpha: 0, duration: 0.01 }, t + 0.5);
        }

        // 5) ...e o telemóvel ganha balanço para a direita
        //    e sai disparado pela esquerda, a rodar
        t = 13.3;

        // Até onde tem de ir para sair completamente do ecrã pela esquerda
        function exitX() {
            var pos = offsetIn(wrap, hero);
            return -(pos.x + wrap.offsetWidth) - 160;
        }

        // balanço (antecipação)
        tl.to(wrap, {
              x: function () { return target().x + 46; },
              rotation: 5,
              rotationY: 14,
              duration: 0.4,
              ease: 'power2.out'
          }, t)
          // e lá vai ele
          .to(wrap, {
              x: exitX,
              y: function () { return target().y - 50; },
              rotation: -18,
              rotationY: -38,
              scale: function () { return target().s * 0.88; },
              duration: 0.9,
              ease: 'power3.in'
          }, t + 0.4)
          .to(wrap, { autoAlpha: 0, duration: 0.2, ease: 'none' }, t + 1.1);

        // 6) Frase final: o ícone aparece e as letras descem até ao sítio
        var outro = document.querySelector('.showcase__outro');
        if (outro) {
            var outroIcon = outro.querySelector('.showcase__outro-icon');
            var outroText = outro.querySelector('.showcase__outro-text');
            var outroSplit = pecas(outro.querySelector('.showcase__outro-title'));
            gsap.set([outroIcon, outroText], { autoAlpha: 0 });
            gsap.set(outroSplit, { autoAlpha: 0 });   // perspetiva no CSS (ver .showcase__outro-title div)

            tl.fromTo(outroIcon, { scale: 0.4, rotation: -30, autoAlpha: 0 },
                { scale: 1, rotation: 0, autoAlpha: 1, duration: 0.5, ease: 'back.out(2)', immediateRender: false }, t + 1.0)
              .fromTo(outroSplit, { y: -70, rotationX: INCLINA, autoAlpha: 0 },
                { y: 0, rotationX: 0, autoAlpha: 1, duration: 0.55, ease: 'power3.out', stagger: passo(0.02), immediateRender: false }, t + 1.1)
              .fromTo(outroText, { y: -16, autoAlpha: 0 },
                { y: 0, autoAlpha: 1, duration: 0.5, ease: 'power3.out', immediateRender: false }, t + 1.6);
        }

        // Pequena pausa antes de a página continuar
        tl.to({}, { duration: 0.3 }, t + 2.1);
        tl.addLabel('fim');

        // ---- Passos: o scroll escolhe o ecrã, a animação anda sempre à mesma velocidade ----
        // O início fica preso enquanto fazes scroll. A zona de scroll está dividida
        // em partes iguais, uma por passo (início, mapa, paragens, chegada, alertas,
        // premium, funcionalidades, saída). Mal entras na parte seguinte, a animação
        // vai até lá a uma velocidade fixa, quer o scroll seja lento quer seja rápido.
        var stopNames = ['inicio', 'mapa', 'paragens', 'chegada', 'alertas', 'premium', 'tudo', 'fim']
            .filter(function (name) { return name in tl.labels; });
        var stops = stopNames.map(function (name) { return tl.labels[name]; });
        showcaseParts = stops.length - 1;
        var SPEED = 1.7;          // unidades da linha temporal por segundo (~1,3 s por ecrã), sempre igual
        var FAST_TIME = 1.1;      // só para saltos de links do menu ou depois de saíres do início
        var last = stops.length - 1;
        var current = 0;          // passo onde a animação está (ou para onde vai)
        var playhead = null;      // animação que leva a linha temporal até ao passo
        var playheadFast = false; // se essa animação é das rápidas

        function goTo(index, fast) {
            index = gsap.utils.clamp(0, last, index);
            // Já vai para lá (e à velocidade certa)? Não mexe.
            if (index === current && playhead && (!fast || playheadFast)) return;
            current = index;
            playheadFast = !!fast;

            var target = stops[index];
            var distance = Math.abs(target - tl.time());
            if (playhead) playhead.kill();
            if (distance < 0.001) return;

            var duration = distance / SPEED;
            if (fast) duration = Math.min(duration, FAST_TIME);

            playhead = tl.tweenTo(target, {
                duration: duration,
                ease: 'none'      // ritmo uniforme; cada animação lá dentro já tem a sua suavização
            });
        }

        // Distância de scroll da montra: ~0,6 ecrã por passo
        function stepsLength() { return Math.round(window.innerHeight * 0.6 * showcaseParts); }

        // Espaço vazio a seguir ao início, do tamanho da montra. Enquanto fazes
        // scroll por ele, o início fica preso; no fim, "Sobre nós" (que vem a
        // seguir) sobe por cima do início como uma folha.
        var spacer = document.createElement('div');
        spacer.className = 'showcase-spacer';
        spacer.setAttribute('aria-hidden', 'true');
        hero.parentNode.insertBefore(spacer, hero.nextSibling);
        function sizeSpacer() { spacer.style.height = stepsLength() + 'px'; }
        sizeSpacer();
        ScrollTrigger.addEventListener('refreshInit', sizeSpacer);

        // O início fica preso desde o topo até "Sobre nós" o tapar por completo
        ScrollTrigger.create({
            trigger: hero,
            start: function () { return 'top ' + navbar.offsetHeight; },
            endTrigger: '#bustrack',
            end: function () { return 'top ' + navbar.offsetHeight; },
            pin: true,
            pinSpacing: false,      // o espaço já existe (o spacer de cima)
            anticipatePin: 1
        });

        // Em que passo estás? Usa o scroll "verdadeiro" (para onde a página vai),
        // e não a posição já suavizada pelo ScrollSmoother: assim o telemóvel
        // reage logo que rodas a roda do rato, e não ~1 s depois.
        // Basta entrar 12% na parte seguinte para avançar (e o mesmo para voltar
        // atrás), assim um scroll pequeno já conta.
        var lastY = 0;
        // Ler window.scrollY obriga o browser a pôr o layout em dia. No evento de scroll
        // isso é de graça (ainda ninguém mexeu na página nesta imagem); dentro do
        // ScrollTrigger (depois de o GSAP animar) já obrigava a recalcular tudo.
        // Por isso guarda-se o valor no evento e o pickStep usa esse.
        var scrollYNow = window.scrollY;
        function onWindowScroll() {
            scrollYNow = window.scrollY;
            pickStep();
        }
        function pickStep() {
            if (!showcaseST) return;
            var y = scrollYNow;
            var direction = y >= lastY ? 1 : -1;
            var drop = lastY - y;     // quanto subiu desde a última vez
            lastY = y;

            // No telemóvel, enquanto um deslize leva a página ao ecrã seguinte, é o
            // deslize que escolhe o ecrã (aqui, a meio do caminho, voltava atrás)
            if (touchStepping || (touchLocked && !linkScrolling)) {
                if (y > showcaseST.start && introTL && introTL.isActive()) introTL.progress(1);
                return;
            }

            // A voltar ao início: a montra não mexe até o salto acabar
            if (aVoltar) return;

            // Scroll para cima dentro da montra: em vez de os ecrãs andarem todos
            // para trás, o início volta logo ao ecrã normal (ver voltarAoInicio)
            if (drop > 3 && !linkScrolling && y < showcaseST.end &&
                (current > 0 || tl.time() > stops[0] + 0.01)) {
                voltarAoInicio(false);
                return;
            }

            var progress = gsap.utils.clamp(0, 1, (y - showcaseST.start) / (showcaseST.end - showcaseST.start));

            // Se começares o scroll antes de a abertura acabar, ela salta
            // logo para o fim (senão as duas animações lutavam pelo texto)
            if (progress > 0 && introTL && introTL.isActive()) introTL.progress(1);

            var raw = progress * last;
            var index = direction > 0 ? Math.ceil(raw - 0.12) : Math.floor(raw + 0.12);
            if (progress === 0) index = 0;
            if (progress === 1) index = last;
            goTo(index, linkScrolling);
        }
        window.addEventListener('scroll', onWindowScroll, { passive: true });

        // Os passos: o scroll pelo spacer escolhe o ecrã da montra
        // (começa logo no topo da página e acaba quando o spacer acaba)
        var savedTime = 0;
        showcaseST = ScrollTrigger.create({
            trigger: spacer,
            start: 0,               // o primeiro pixel de scroll já conta
            end: 'bottom bottom',

            onUpdate: function () { pickStep(); },

            // Quando o ecrã muda de tamanho, as posições do telemóvel são recalculadas
            onRefreshInit: function () {
                savedTime = tl.time();
                if (playhead) playhead.kill();
                playhead = null;
                tl.time(0);
            },
            onRefresh: function () {
                tl.invalidate();
                if (!introTL) tl.progress(1, true);   // prepara tudo já (ver warmShowcase)
                tl.time(savedTime);
            }
        });

        // O GSAP só lê o ponto de partida de cada animação quando chega a ela: a meio
        // do scroll, em cada ecrã novo, lia e escrevia estilos em dezenas de elementos
        // e a montra engasgava. Ir ao fim e voltar, com a página parada e sem mostrar
        // nada pelo meio, deixa todas prontas. Não se faz durante a abertura, porque
        // o texto do início ainda não está no sítio final.
        // Vai em partes, uma por pausa do browser: de uma só vez prendia a página cerca
        // de meio segundo num computador lento. Se a pessoa começa a andar, para por aqui.
        var PARTES = 12, parte = 0;
        warmShowcase = function () {
            if (introTL || playhead || tl.time() > 0 || parte >= PARTES) return;
            parte++;
            tl.time(tl.duration() * parte / PARTES, true).time(0, true);
            if (parte >= PARTES) return;
            if (window.requestIdleCallback) requestIdleCallback(warmShowcase, { timeout: 400 });
            else setTimeout(warmShowcase, 50);
        };

        touchSteps();

        // Para o link "Início": a montra volta logo ao primeiro passo, sem
        // passar pelos ecrãs todos para trás (ver voltarAoInicio)
        showcaseReset = function () {
            if (playhead) playhead.kill();
            playhead = null;
            playheadFast = false;
            current = 0;
            lastY = 0;
            tl.time(stops[0]);
        };

        // ---- Telemóvel: um deslize do dedo = um passo ----
        // No telemóvel o scroll continua a andar sozinho depois de largares o dedo
        // (inércia), e como cada passo só tem ~0,6 ecrã, um deslize saltava 2 ou 3
        // ecrãs da montra. Aqui, dentro da montra, o scroll normal fica desligado:
        // cada deslize avança (ou recua) exatamente um passo. No último passo,
        // o deslize seguinte larga a montra e a página continua normalmente.
        function touchSteps() {
            if (!ScrollTrigger.observe) return;
            if (!window.matchMedia('(pointer: coarse)').matches) return;

            var busy = false;
            var release = null;
            var nextSection = document.querySelector('#bustrack');

            function stepY(i) {
                return showcaseST.start + (showcaseST.end - showcaseST.start) * i / last;
            }

            var zone = null;   // ScrollTrigger da montra + passagem (criado mais abaixo)
            var navbarEl = document.querySelector('.navbar');
            function navH() { return navbarEl ? navbarEl.offsetHeight : 0; }

            // Onde a passagem acaba: "O que é o BussTrack?" já tapa o início todo
            // (o fim da zona está 2 px antes disso)
            function exitY() {
                return zone ? zone.end + 2 : showcaseST.end + window.innerHeight;
            }

            function scrollNow() {
                var s = window.ScrollSmoother && ScrollSmoother.get();
                return s ? s.scrollTop() : window.scrollY;
            }
            function scrollSet(y) {
                var s = window.ScrollSmoother && ScrollSmoother.get();
                if (s) s.scrollTop(y); else window.scrollTo(0, y);
            }

            function lock(on) {
                touchLocked = on;
                if (on) observer.enable(); else observer.disable();
            }

            // Pára a inércia do dedo: depois de um deslize forte a página continuava
            // a andar sozinha e a montra recuava (ou avançava) mais um ecrã.
            // Com o overflow escondido o browser corta a inércia; o scroll feito
            // por código continua a funcionar.
            var hold = null;
            function holdScroll(seconds) {
                root.classList.add('bt-hold');
                if (hold) hold.kill();
                hold = gsap.delayedCall(seconds, function () { root.classList.remove('bt-hold'); });
            }

            // Leva a página até "y" sem deixar o dedo interromper, e só aceita o
            // deslize seguinte depois de "wait" segundos
            function glide(y, duration, wait) {
                busy = true;
                touchStepping = true;
                if (release) release.kill();
                holdScroll(duration + 0.15);
                scrollToY(y, duration, function () {
                    touchStepping = false;
                    // Saiu da montra: o scroll volta a ser o normal
                    if (scrollNow() > exitY() - 2) lock(false);
                }, 'power3.out');
                release = gsap.delayedCall(wait, function () { busy = false; });
            }

            // A passagem entre o último ecrã e "O que é o BussTrack?" anda sempre
            // inteira, nos dois sentidos: começa logo rápido, como se seguisse o
            // dedo, e só abranda no fim. Antes, a meio da passagem o scroll era
            // livre e a folha podia ficar parada a meio do ecrã.
            function leave() {
                glide(exitY(), 0.95, 0.95);
            }
            // Voltar para trás (deslize para baixo, ou vindo de baixo): o início
            // volta logo ao ecrã normal, sem os ecrãs andarem todos para trás
            function comeBack() {
                busy = true;
                if (release) release.kill();
                voltarAoInicio(false);
                release = gsap.delayedCall(0.75, function () { busy = false; });
            }

            function step(dir) {
                if (busy || linkScrolling) return;

                // A meio da passagem (por exemplo, se um link a interrompeu)
                if (scrollNow() > stepY(last) + 4) {
                    if (dir > 0) leave(); else comeBack();
                    return;
                }

                var next = current + dir;
                if (next < 0) return;                 // já está no primeiro ecrã
                if (dir < 0) { comeBack(); return; }  // para trás: volta logo ao início
                if (next > last) { leave(); return; } // depois do último ecrã: sai da montra

                goTo(next);
                // Só aceita o deslize seguinte quando o ecrã já mudou quase todo
                glide(stepY(next), 0.6, Math.max(0.75, Math.abs(stops[next] - stops[next - dir]) / SPEED * 0.75));
            }

            // Um toque = um passo: num deslize lento, o dedo ainda a mexer quando "busy"
            // acabava contava outra vez e a montra saltava ecrãs
            var toqueNovo = true;
            function deslize(dir) {
                if (!toqueNovo || busy || linkScrolling) return;
                toqueNovo = false;
                step(dir);
            }

            var observer = ScrollTrigger.observe({
                target: window,
                type: 'touch',
                preventDefault: true,     // desliga o scroll normal (e a inércia) dentro da montra
                tolerance: 12,            // ignora toques e pequenos tremores do dedo
                ignore: '.nav, .menu-toggle',
                onPress: function () { toqueNovo = true; },
                onUp: function () { deslize(1); },     // dedo para cima = avançar
                onDown: function () { deslize(-1); }   // dedo para baixo = recuar
            });

            // A montra e a passagem contam como "dentro" (scroll por deslizes);
            // a partir de "O que é o BussTrack?" o scroll volta a ser o normal.
            zone = ScrollTrigger.create({
                trigger: spacer,
                start: -10,                                      // o topo da página já conta como dentro
                endTrigger: nextSection || spacer,
                end: function () { return nextSection ? 'top ' + (navH() + 2) : 'bottom top'; },
                onToggle: function (self) {
                    if (self.isActive) lock(true);
                    else if (!touchStepping) lock(false);
                },
                // Vieste de baixo (scroll normal) e entraste na passagem:
                // volta ao último ecrã numa só animação, em vez de ficar a meio
                onEnterBack: function () {
                    if (linkScrolling) return;
                    lock(true);
                    comeBack();
                }
            });

            lock(scrollNow() <= exitY() - 2);

            // Dentro da montra a página fica sempre no sítio do ecrã atual: se ainda
            // sobrar inércia (ou um scroll que não foi um deslize), volta logo para lá
            window.addEventListener('scroll', function () {
                if (!touchLocked || touchStepping || linkScrolling || aVoltar) return;
                var y = scrollNow();
                if (y > stepY(last) + 4) return;           // na passagem: trata o onEnterBack
                var target = stepY(current);
                if (Math.abs(y - target) > 3) scrollSet(target);
            }, { passive: true });
        }

        // O link "Funcionalidades" (menu, pontos e setas) passa a levar à etapa das
        // funcionalidades. A secção normal fica escondida e o id vai para um
        // marcador invisível, posto no sítio do scroll onde essa etapa aparece.
        var oldSection = document.querySelector('.features-fallback');
        var tudoIndex = stopNames.indexOf('tudo');
        if (allBox && oldSection && tudoIndex > 0) {
            oldSection.removeAttribute('id');

            var marker = document.createElement('div');
            marker.id = 'funcionalidades';
            marker.className = 'showcase-anchor';
            marker.setAttribute('aria-hidden', 'true');
            spacer.parentNode.insertBefore(marker, spacer.nextSibling);

            // Agora as funcionalidades aparecem logo a seguir ao início: o link do
            // menu e o ponto lateral passam para depois de "Início", senão o destaque
            // saltava de "Início" para "Funcionalidades" e depois voltava para trás
            document.querySelectorAll('.nav, .dots').forEach(function (list) {
                var first = list.querySelector('a[href="#inicio"]');
                var feat = list.querySelector('a[href="#funcionalidades"]');
                if (first && feat) list.insertBefore(feat, first.nextSibling);
            });

            var placeMarker = function () {
                // Scroll onde a etapa aparece: um pouco depois do início da parte "tudo"
                // (para o passo contar logo)
                var y = showcaseST.start + (showcaseST.end - showcaseST.start) * (tudoIndex + 0.05) / showcaseParts;
                // sectionY(marcador) tem de dar "y": mede onde o marcador está com top 0
                // e empurra-o o que faltar
                marker.style.top = '0px';
                var base = sectionY(marker);
                marker.style.top = Math.round(y - base) + 'px';
            };
            ScrollTrigger.addEventListener('refresh', placeMarker);
            placeMarker();
        }
    }

    // Partículas de luz: pontinhos que nascem por baixo do telemóvel,
    // sobem devagar e desaparecem, sempre em sítios diferentes
    function sparks(box, count) {
        var rand = gsap.utils.random;
        for (var i = 0; i < count; i++) {
            (function (dot) {
                box.appendChild(dot);
                sparkState.dots.push(dot);
                function loop(first) {
                    var dur = rand(3.5, 6.5);
                    var delay = first ? rand(0, 4) : rand(0, 1.5);
                    var k = escala();   // no 4K o telemóvel é maior: as partículas espalham-se na mesma proporção
                    gsap.set(dot, { x: rand(-240, 240) * k, y: rand(120, 330) * k, scale: rand(0.4, 1.3), autoAlpha: 0 });
                    gsap.to(dot, { y: '-=' + rand(280, 520) * k, x: '+=' + rand(-50, 50) * k, duration: dur, delay: delay, ease: 'none', onComplete: loop });
                    gsap.to(dot, { autoAlpha: rand(0.5, 1), duration: dur / 2, delay: delay, ease: 'sine.inOut', yoyo: true, repeat: 1 });
                    // Criadas já em pausa se as partículas não se estão a ver
                    if (sparkState.isPaused()) gsap.getTweensOf(dot).forEach(function (tw) { tw.pause(); });
                }
                loop(true);
            })(document.createElement('i'));
        }
    }

    /* =====================================================
       2b. PASSAGEM PARA A SECÇÃO SEGUINTE (BUSSTRACK)
       Quando a montra acaba, a secção BussTrack sobe por cima do início
       (que continua preso): os cantos da folha endireitam, o
       início escurece e a frase final fica um pouco para trás.
       Para cima acontece o mesmo, ao contrário.
       ===================================================== */
    function handoff() {
        var hero = document.querySelector('.hero');
        var next = document.querySelector('#bustrack');   // a secção que vem logo a seguir ao início
        var navbar = document.querySelector('.navbar');
        if (!hero || !next || !navbar || !showcaseST) return;

        root.classList.add('has-handoff');

        var shade = document.createElement('div');
        shade.className = 'hero__shade';
        hero.appendChild(shade);

        // Só transformações e opacidade (o browser não tem de redesenhar nada).
        // Os cantos arredondados da folha ficam fixos: animá-los obrigava a
        // redesenhar a secção inteira (com o vídeo) em cada imagem.
        gsap.timeline({
            scrollTrigger: {
                trigger: next,
                start: 'top bottom',
                end: function () { return 'top ' + navbar.offsetHeight; },
                scrub: true
            }
        })
            .to('.showcase', { yPercent: -10, scale: 0.92, ease: 'none' }, 0)
            .to(shade, { opacity: 0.7, ease: 'none' }, 0);

        // Quando a secção BussTrack tapa o início por completo, as animações do início
        // (partículas e mapa) ficam em pausa; voltam quando regressas.
        // As do mapa são do CSS (a classe .hero-asleep pára-as); as partículas são do GSAP.
        function sleepHero(sleep) {
            root.classList.toggle('hero-asleep', sleep);
            sparkState.set('asleep', sleep);
        }
        ScrollTrigger.create({
            trigger: next,
            start: function () { return 'top ' + navbar.offsetHeight; },
            onEnter: function () { sleepHero(true); },
            onLeaveBack: function () { sleepHero(false); }
        });

        productIntro(next);
    }

    /* =====================================================
       ENTRADA DAS SECÇÕES BUSSTRACK, COMO FUNCIONA E PLANOS
       Quando a secção chega a meio do ecrã aparece tudo por ordem:
       etiqueta -> título palavra a palavra -> texto -> caixas.
       Ao voltar para cima esconde-se ao contrário (mais depressa),
       para repetir da próxima vez que desces.
       ===================================================== */
    function sectionReveal(section, buildBoxes, start) {
        var title = section && section.querySelector('.section-title');
        if (!title) return null;

        var eyebrow = section.querySelector('.section-header .eyebrow');
        var lead = section.querySelector('.section-header .section-lead');
        var boxes = [];

        var tl = gsap.timeline({
            paused: true,
            defaults: { ease: 'power3.out' },
            // Enquanto o GSAP mexe nas caixas, o hover do CSS fica desligado
            onStart: function () { startAnim(boxes); },
            onComplete: function () { boxes.forEach(function (b) { b.classList.remove('is-animating'); }); }
        });

        if (eyebrow) tl.from(eyebrow, { autoAlpha: 0, y: 10, letterSpacing: px(8), duration: 0.6 }, 0);
        tl.from(splitWords(title).words, { yPercent: 110, duration: 0.7, stagger: 0.06, ease: 'power4.out' }, 0.08);
        if (lead) tl.from(lead, { autoAlpha: 0, y: 20, duration: 0.6 }, 0.3);

        // Cada secção acrescenta as suas caixas (a partir de 0.45 s)
        boxes = buildBoxes(tl, 0.45) || [];

        ScrollTrigger.create({
            trigger: section,
            start: start || 'top 60%',
            onEnter: function () { tl.timeScale(1).play(); },
            onLeaveBack: function () { tl.timeScale(1.6).reverse(); }
        });
        return tl;
    }

    // BussTrack: as duas caixas sobem, o ícone salta, texto e lista linha a linha
    function productIntro(section) {
        sectionReveal(section, function (tl, at) {
            var cardsBox = gsap.utils.toArray(section.querySelectorAll('.product-grid > .card'));
            var icons = cardsBox.map(function (c) { return c.querySelector('.icon-box'); }).filter(Boolean);
            var cardTitles = cardsBox.map(function (c) { return c.querySelector('.card__title'); }).filter(Boolean);
            var bodies = gsap.utils.toArray(section.querySelectorAll('.product-grid .card > p, .product-grid .list li'));

            tl.from(cardsBox, { autoAlpha: 0, y: 60, scale: 0.96, duration: 0.7, stagger: 0.15 }, at)
              .from(icons, { scale: 0, rotation: -25, duration: 0.5, stagger: 0.15, ease: 'back.out(2.2)' }, at + 0.2)
              .from(cardTitles, { autoAlpha: 0, x: -12, duration: 0.45, stagger: 0.15 }, at + 0.25)
              .from(bodies, { autoAlpha: 0, x: -14, duration: 0.4, stagger: 0.06 }, at + 0.4);
            return cardsBox;
        // Computador: quando a folha já tapa meio ecrã. Telemóvel: logo que a folha
        // começa a subir (a passagem lá é uma animação rápida, e a folha subia vazia)
        }, window.matchMedia('(pointer: coarse)').matches ? 'top 95%' : 'top 55%');
    }

    // Como funciona: a linha de autocarro desenha-se da esquerda para a direita
    // e cada paragem (1, 2, 3) acende quando a linha chega lá; a caixa sobe a seguir
    function stepsIntro() {
        var section = document.querySelector('#como-funciona');
        if (!section || !section.querySelector('.steps')) return;

        sectionReveal(section, function (tl, at) {
            var steps = gsap.utils.toArray(section.querySelectorAll('.step'));
            var line = section.querySelector('.steps__route-line');
            var lineShown = line && line.offsetParent !== null;   // escondida no telemóvel
            var travel = 1.1;                                       // tempo da linha de 1 a 3

            if (lineShown) {
                tl.fromTo(line, { scaleX: 0 }, { scaleX: 1, duration: travel, ease: 'power1.inOut', immediateRender: true }, at);
            }

            steps.forEach(function (step, i) {
                var when = at + (lineShown ? (travel * i) / Math.max(1, steps.length - 1) : i * 0.2);
                // (a paragem está dentro da caixa: a caixa aparece primeiro, a paragem salta logo a seguir)
                tl.from(step, { autoAlpha: 0, y: 50, duration: 0.7 }, when)
                  .from(step.querySelector('.step__stop'), { scale: 0, duration: 0.5, ease: 'back.out(3)' }, when + 0.12)
                  .from(step.querySelector('.card__icon'), { scale: 0, rotation: -25, duration: 0.5, ease: 'back.out(2.2)' }, when + 0.3)
                  .from(step.querySelectorAll('.card__title, p'), { autoAlpha: 0, y: 12, duration: 0.45, stagger: 0.08 }, when + 0.35);
            });

            // A paragem e o ícone têm transição de CSS no transform (para o hover):
            // também ficam com .is-animating, senão o GSAP lia o tamanho a meio
            // da transição e eles acabavam com tamanho 0
            return steps.concat(gsap.utils.toArray(section.querySelectorAll('.step__stop, .step .card__icon')));
        });
    }

    /* =====================================================
       2e. PONTOS LATERAIS
       Não aparecem no início nem durante a montra do telemóvel.
       Quando a secção BussTrack começa a subir, entram um a um:
       deslizam da direita e crescem com um pequeno balanço.
       Se voltares ao início, saem ao contrário.
       ===================================================== */
    function sideDots() {
        var dots = document.querySelector('.dots');
        var items = gsap.utils.toArray('.dots__dot');
        var next = document.querySelector('#bustrack');
        if (!dots || !items.length || !next) return;

        gsap.set(dots, { autoAlpha: 0 });

        function done() { dots.classList.remove('is-revealing'); }

        var tl = gsap.timeline({ paused: true, onComplete: done, onReverseComplete: done })
            .set(dots, { autoAlpha: 1 })
            .fromTo(items,
                { '--pop': 0, '--dx': '28px', opacity: 0 },
                { '--pop': 1, '--dx': '0px', opacity: 1, duration: 0.55, ease: 'back.out(2.4)', stagger: 0.07 });

        ScrollTrigger.create({
            trigger: next,
            start: 'top 85%',
            // Só aparecem ao descer e só saem ao voltar ao início
            // (com "onToggle" desapareciam no fim da página)
            onEnter: function () {
                dots.classList.add('is-revealing');
                tl.play();
            },
            onLeaveBack: function () {
                dots.classList.add('is-revealing');
                tl.reverse();
            }
        });
    }

    /* =====================================================
       2d. NAVEGAÇÃO COM AS SETAS (modo apresentação)
       ↓ / PageDown / Espaço  -> passo seguinte
       ↑ / PageUp             -> passo anterior
       Na montra do início, cada passo é um ecrã da app; depois
       disso, cada passo é uma secção. Funciona também com os
       comandos de apresentação (enviam PageDown / PageUp).
       ===================================================== */
    function keyboardNav() {
        var navbar = document.querySelector('.navbar');
        var SECTIONS = ['#bustrack', '#como-funciona', '#funcionalidades', '#planos', '#sobre-nos', '#contactos'];
        var lastTarget = null;      // para onde mandámos a página da última vez
        var lastTime = 0;

        function smoother() { return window.ScrollSmoother && ScrollSmoother.get(); }
        function scrollNow() { var s = smoother(); return s ? s.scrollTop() : window.scrollY; }
        function navH() { return navbar ? navbar.offsetHeight : 0; }

        // Todas as paragens possíveis, em píxeis de scroll, por ordem
        function stops() {
            var list = [0];

            // Passos da montra: o início de cada parte do spacer
            if (showcaseST) {
                for (var i = 1; i <= showcaseParts; i++) {
                    list.push(showcaseST.start + (showcaseST.end - showcaseST.start) * i / showcaseParts);
                }
            }

            // Secções (com o topo logo abaixo da barra de navegação)
            SECTIONS.forEach(function (id) {
                var el = document.querySelector(id);
                // (o marcador das funcionalidades já é um dos passos da montra)
                if (el && !el.classList.contains('showcase-anchor')) list.push(sectionY(el));
            });

            var max = ScrollTrigger.maxScroll(window);
            list.push(max);   // fim da página (rodapé com os contactos)
            // Nada pode passar do fim da página (o rodapé é mais baixo que o ecrã)
            return list.map(function (y) { return Math.round(Math.min(y, max)); })
                .sort(function (a, b) { return a - b; });
        }

        function goToY(y) {
            lastTarget = y;
            lastTime = Date.now();
            scrollToY(y, 0.9);
        }

        document.addEventListener('keydown', function (e) {
            if (e.altKey || e.ctrlKey || e.metaKey) return;
            var tag = (e.target.tagName || '').toLowerCase();
            if (tag === 'input' || tag === 'textarea' || tag === 'select' || e.target.isContentEditable) return;

            var down = e.key === 'ArrowDown' || e.key === 'PageDown' || (e.key === ' ' && !e.shiftKey);
            var up = e.key === 'ArrowUp' || e.key === 'PageUp' || (e.key === ' ' && e.shiftKey);
            if (!down && !up) return;

            // O Espaço num botão/link continua a carregar nele
            if (e.key === ' ' && (tag === 'button' || tag === 'a')) return;

            e.preventDefault();

            // Se carregares várias vezes seguidas, conta a partir de onde a página vai,
            // não de onde ainda está (assim cada tecla avança mesmo um passo)
            var from = (lastTarget !== null && Date.now() - lastTime < 900) ? lastTarget : scrollNow();
            var list = stops();
            var target = null;
            var i;

            if (down) {
                for (i = 0; i < list.length; i++) {
                    if (list[i] > from + 4) { target = list[i]; break; }
                }
            } else {
                for (i = list.length - 1; i >= 0; i--) {
                    if (list[i] < from - 4) { target = list[i]; break; }
                }
            }

            if (target !== null) goToY(target);
        });
    }

    /* =====================================================
       2c. SCROLL SUAVE (ScrollSmoother)
       O scroll do rato deixa de andar "aos saltos": a página
       desliza com um pouco de inércia, em todo o site.
       No telemóvel fica o scroll normal do dedo (já é suave).
       ===================================================== */
    function smoothScroll() {
        if (!window.ScrollSmoother || !document.getElementById('smooth-wrapper')) return;
        // O "scroll-behavior: smooth" do CSS tem de estar desligado ANTES de o
        // ScrollSmoother arrancar (senão ele guarda-o e volta a pô-lo, e o scroll
        // feito por código - setas e links do menu - deixa de funcionar)
        root.classList.add('gsap-scroll');
        root.style.scrollBehavior = 'auto';
        root.classList.add('has-smoother');
        ScrollSmoother.create({
            wrapper: '#smooth-wrapper',
            content: '#smooth-content',
            smooth: 1,            // segundos que a página leva a "apanhar" o scroll
            smoothTouch: false,
            effects: false
        });
    }

    function phoneTilt() {
        var hero = document.querySelector('.hero');
        var phone = document.querySelector('.phone');
        if (!hero || !phone) return;

        // Só em ecrãs com rato
        if (!window.matchMedia('(hover: hover) and (pointer: fine)').matches) return;

        gsap.set(phone, { transformPerspective: 1000 });

        // O telemóvel inclina-se para o rato (também durante a montra:
        // esta inclinação soma-se ao movimento do scroll, que é feito na caixa de fora)
        var rotY = gsap.quickTo(phone, 'rotationY', { duration: 0.7, ease: 'power3' });
        var rotX = gsap.quickTo(phone, 'rotationX', { duration: 0.7, ease: 'power3' });

        // Reflexo de vidro no ecrã: desliza para o lado contrário ao rato
        var glare = phone.querySelector('.phone__glare');
        var glareX = glare ? gsap.quickTo(glare, 'xPercent', { duration: 0.8, ease: 'power3' }) : null;

        // Foco de luz no fundo do início, que segue o rato
        var spot = document.createElement('div');
        spot.className = 'hero__spotlight';
        spot.setAttribute('aria-hidden', 'true');
        hero.appendChild(spot);
        gsap.set(spot, { x: hero.clientWidth * 0.7, y: hero.clientHeight * 0.4, autoAlpha: 0 });
        var spotX = gsap.quickTo(spot, 'x', { duration: 0.9, ease: 'power3' });
        var spotY = gsap.quickTo(spot, 'y', { duration: 0.9, ease: 'power3' });

        // Posição do rato no ecrã (-0.5 a 0.5) -> graus de inclinação
        var toDeg = gsap.utils.mapRange(-0.5, 0.5, -9, 9);

        // Onde está o início no ecrã. Medir isto obriga o browser a acabar o layout,
        // por isso só se mede de novo depois de um scroll ou de mudar o tamanho
        // (e não em cada movimento do rato, que são dezenas por segundo)
        var heroBox = null;
        function forgetBox() { heroBox = null; }
        window.addEventListener('scroll', forgetBox, { passive: true });
        window.addEventListener('resize', forgetBox);
        // O scroll suave ainda anda um pouco depois do último evento de scroll
        ScrollTrigger.addEventListener('scrollEnd', forgetBox);
        ScrollTrigger.addEventListener('refresh', forgetBox);

        // O foco de luz só acende/apaga quando muda de estado (antes criava
        // uma animação nova a cada movimento do rato)
        var spotOn = false;
        function showSpot(on) {
            if (on === spotOn) return;
            spotOn = on;
            gsap.to(spot, { autoAlpha: on ? 1 : 0, duration: 0.6, overwrite: 'auto' });
        }

        function onMove(e) {
            var x = e.clientX / window.innerWidth - 0.5;
            var y = e.clientY / window.innerHeight - 0.5;
            rotY(toDeg(x));
            rotX(-toDeg(y));
            if (glareX) glareX(-x * 40);

            if (!heroBox) heroBox = hero.getBoundingClientRect();
            spotX(e.clientX - heroBox.left);
            spotY(e.clientY - heroBox.top);
            showSpot(true);
        }

        function onLeave() {
            rotY(0); rotX(0);
            if (glareX) glareX(0);
            showSpot(false);
        }

        hero.addEventListener('mousemove', onMove);
        hero.addEventListener('mouseleave', onLeave);
    }


    /* =====================================================
       3. BARRA DE PROGRESSO + SOMBRA DA NAVEGAÇÃO
       ===================================================== */
    function scrollProgress() {
        var bar = document.createElement('div');
        bar.className = 'scroll-progress';
        bar.setAttribute('aria-hidden', 'true');
        document.body.appendChild(bar);

        gsap.set(bar, { scaleX: 0, transformOrigin: '0% 50%' });
        gsap.to(bar, {
            scaleX: 1,
            ease: 'none',
            scrollTrigger: { start: 0, end: 'max', scrub: 0.3 }
        });

        // A barra de navegação ganha sombra quando já não estás no topo
        ScrollTrigger.create({
            start: 10,
            end: 'max',
            toggleClass: { targets: '.navbar', className: 'is-scrolled' }
        });
    }


    /* =====================================================
       4. CABEÇALHOS DAS SECÇÕES
       Etiqueta (eyebrow) aproxima as letras, título sobe palavra
       a palavra, texto e botão aparecem a seguir.
       ===================================================== */
    function sectionHeaders() {
        gsap.utils.toArray('.section-title').forEach(function (titleEl) {
            // A secção BussTrack tem entrada própria (productIntro, na passagem da montra)
            if (titleEl.closest('#bustrack') && root.classList.contains('has-handoff')) return;
            // Como funciona e Planos também (stepsIntro e plans, com sectionReveal)
            if (titleEl.closest('#como-funciona, #planos')) return;
            var box = titleEl.closest('.section-header, .split__text') || titleEl.parentElement;
            var eyebrow = box.querySelector('.eyebrow');
            var texts = box.querySelectorAll(':scope > .section-lead, :scope > .lead');
            var button = box.querySelector(':scope > .btn');
            var split = splitWords(titleEl);

            if (button) startAnim(button);

            var tl = gsap.timeline({
                scrollTrigger: { trigger: box, start: 'top 92%', once: true },
                onComplete: function () {
                    split.revert();
                    if (button) endAnim(button);
                }
            });

            if (eyebrow) {
                tl.from(eyebrow, { autoAlpha: 0, y: 10, letterSpacing: px(8), duration: 0.7 }, 0);
            }
            tl.from(split.words, { yPercent: 110, duration: 0.8, stagger: 0.06, ease: 'power4.out' }, 0.1);
            if (texts.length) {
                tl.from(texts, { y: 20, autoAlpha: 0, stagger: 0.12 }, 0.35);
            }
            if (button) {
                tl.from(button, { y: 20, autoAlpha: 0 }, '-=0.4');
            }
        });
    }


    /* =====================================================
       5. CARDS
       Os cards que entram no ecrã ao mesmo tempo aparecem
       em grupo, um a seguir ao outro. O ícone "salta" e as
       listas aparecem linha a linha.
       ===================================================== */
    function cards() {
        // As caixas da secção BussTrack só entram aqui se não houver a passagem da montra
        // (com ela, têm entrada própria em productIntro)
        var all = gsap.utils.toArray('.grid > .card, .stack > .card' +
            (root.classList.contains('has-handoff') ? '' : ', .product-grid > .card'))
            // Os passos do "Como funciona" têm entrada própria (stepsIntro)
            .filter(function (card) { return !card.classList.contains('step'); });
        if (!all.length) return;

        gsap.set(all, { autoAlpha: 0, y: 50 });

        ScrollTrigger.batch(all, {
            start: 'top 96%',
            once: true,
            onEnter: function (batch) {
                startAnim(batch);

                var icons = [];
                var items = [];
                batch.forEach(function (card) {
                    var icon = card.querySelector('.card__icon, .icon-box');
                    if (icon) icons.push(icon);
                    items = items.concat(gsap.utils.toArray(card.querySelectorAll('.list li')));
                });

                var tl = gsap.timeline({
                    onComplete: function () {
                        endAnim(batch);
                        gsap.set(icons.concat(items), { clearProps: 'transform,opacity,visibility' });
                    }
                });

                tl.to(batch, { autoAlpha: 1, y: 0, duration: 0.8, stagger: 0.12 }, 0);
                if (icons.length) {
                    tl.from(icons, { scale: 0, rotation: -25, duration: 0.6, stagger: 0.12, ease: 'back.out(2.2)' }, 0.15);
                }
                if (items.length) {
                    tl.from(items, { x: -16, autoAlpha: 0, duration: 0.45, stagger: 0.07 }, 0.4);
                }
            }
        });
    }


    /* =====================================================
       5b. SOBRE NÓS (página de chamada)
       - A foto do autocarro afasta-se devagar enquanto a secção passa.
       - Quando a secção chega: a etiqueta aproxima as letras, a frase
         sobe de dentro de uma "janela" e o botão aparece suavemente.
       - O efeito do botão ao passar o rato é só CSS (sobe um pouco).
       ===================================================== */
    function aboutSection() {
        var sec = document.querySelector('.about');
        if (!sec) return;

        var img = sec.querySelector('.about__bg video, .about__bg img');
        var video = sec.querySelector('.about__bg video');

        // O vídeo só toca quando a secção está à vista (poupa bateria e processador)
        if (video) {
            // Começa a descarregar um ecrã antes de a secção aparecer
            // (no index.html está com preload="none": não pesa na abertura da página)
            ScrollTrigger.create({
                trigger: sec,
                start: 'top bottom+=100%',
                once: true,
                onEnter: function () {
                    if (video.preload !== 'auto') {
                        video.preload = 'auto';
                        video.load();
                    }
                }
            });

            var videoST = ScrollTrigger.create({
                trigger: sec,
                start: 'top bottom',
                end: 'bottom top',
                onToggle: function (self) {
                    if (self.isActive) {
                        var p = video.play();
                        if (p && p.catch) p.catch(function () {});
                    } else {
                        video.pause();
                    }
                }
            });
            // Ao abrir a página (no topo) a secção ainda não está à vista: fica em pausa
            if (!videoST.isActive) video.pause();
        }
        var eyebrow = sec.querySelector('.about__eyebrow');
        var title = sec.querySelector('.about__title');
        var cta = sec.querySelector('.about__cta');   // caixa do botão (o hover fica no CSS)

        // Fundo: começa mais perto e vai-se afastando (efeito de câmara)
        if (img) {
            gsap.fromTo(img, { scale: 1.22, yPercent: -3 }, {
                scale: 1.05,
                yPercent: 3,
                ease: 'none',
                scrollTrigger: { trigger: sec, start: 'top bottom', end: 'bottom top', scrub: true }
            });
        }

        // Entrada do conteúdo (e saída ao contrário se voltares para cima)
        gsap.timeline({
            scrollTrigger: { trigger: sec, start: 'top 55%', toggleActions: 'play none none reverse' }
        })
            .fromTo(eyebrow, { y: 20, autoAlpha: 0, letterSpacing: px(12) },
                { y: 0, autoAlpha: 1, letterSpacing: px(3), duration: 0.8 }, 0)
            .fromTo(title, { y: 50, autoAlpha: 0, clipPath: 'inset(0% 0% 100% 0%)' },
                { y: 0, autoAlpha: 1, clipPath: 'inset(-20% -5% -20% -5%)', duration: 1.1, ease: 'power4.out' }, 0.1)
            // O botão só aparece de mansinho, sem saltos
            .fromTo(cta, { y: 16, autoAlpha: 0 },
                { y: 0, autoAlpha: 1, duration: 0.6, ease: 'power2.out' }, 0.5);
    }


    /* =====================================================
       6. IMAGENS
       Abrem como uma cortina (do lado de fora para dentro)
       e depois mexem-se um pouco mais devagar que o scroll.
       ===================================================== */
    function images() {
        gsap.utils.toArray('.split__media').forEach(function (media) {
            var img = media.querySelector('img');
            if (!img) return;

            // No computador a imagem do produto está à direita: abre da direita
            var fromRight = !!media.closest('#bustrack') && isDesktop();
            var hidden = fromRight
                ? 'inset(0% 0% 0% 100% round 16px)'
                : 'inset(0% 100% 0% 0% round 16px)';
            var shown = 'inset(0% 0% 0% 0% round 16px)';

            gsap.timeline({ scrollTrigger: { trigger: media, start: 'top 92%', once: true } })
                .fromTo(media, { clipPath: hidden }, { clipPath: shown, duration: 1.3, ease: 'power4.inOut' }, 0)
                .fromTo(img, { scale: 1.35 }, { scale: 1.12, duration: 1.6 }, 0);

            // Parallax (a imagem fica ampliada 12% para nunca se verem as bordas)
            gsap.fromTo(img, { yPercent: -4 }, {
                yPercent: 4,
                ease: 'none',
                scrollTrigger: { trigger: media, start: 'top bottom', end: 'bottom top', scrub: true }
            });
        });
    }


    /* =====================================================
       7. PLANOS
       ===================================================== */
    // Os planos entram com o cabeçalho (sectionReveal): o Gratuito vem da esquerda,
    // o Premium da direita (no telemóvel vêm de baixo), a etiqueta "Recomendado"
    // salta, o preço conta desde 0 e a lista e o botão aparecem a seguir.
    function plans() {
        var section = document.querySelector('#planos');
        var cardsEls = gsap.utils.toArray('.plan');
        if (!section || !cardsEls.length) return;

        var tl = sectionReveal(section, function (tl, at) {
            var desktop = isDesktop();
            var buttons = gsap.utils.toArray('.plan .btn--plan');

            tl.from(cardsEls, {
                autoAlpha: 0,
                y: 60,
                x: function (i) { return desktop ? (i === 0 ? -70 : 70) : 0; },
                rotation: function (i) { return desktop ? (i === 0 ? -4 : 4) : 0; },
                duration: 1,
                stagger: 0.15
            }, at)
              .from('.plan__badge', { scale: 0, rotation: -12, duration: 0.5, ease: 'back.out(3)' }, at + 0.7)
              .from('.plan__features li', { x: -14, autoAlpha: 0, duration: 0.35, stagger: 0.03 }, at + 0.45)
              .from(buttons, { y: 16, autoAlpha: 0, duration: 0.5, stagger: 0.15 }, at + 0.9);

            // Preço a contar desde 0 (ex.: 0,00€ -> 2,99€)
            gsap.utils.toArray('.plan__value').forEach(function (el) {
                var text = el.textContent.trim();
                var value = parseFloat(text.replace(',', '.'));
                if (!value) return;

                var decimals = (text.split(',')[1] || '').replace(/\D/g, '').length;
                var counter = { v: 0 };
                var show = function () { el.textContent = counter.v.toFixed(decimals).replace('.', ',') + '€'; };
                show();

                tl.to(counter, { v: value, duration: 1.4, ease: 'power2.out', onUpdate: show }, at + 0.35);
            });

            return cardsEls.concat(buttons);
        });

        if (tl) {
            tl.eventCallback('onComplete', function () {
                cardsEls.concat(gsap.utils.toArray('.plan .btn--plan')).forEach(function (b) { b.classList.remove('is-animating'); });
            });
        }
    }


    /* =====================================================
       8. CONTACTOS
       ===================================================== */
    function contact() {
        var card = document.querySelector('.contact-card');
        if (!card) return;

        gsap.timeline({
            scrollTrigger: { trigger: card, start: 'top 92%', once: true },
            onComplete: function () {
                gsap.set(card.querySelectorAll('*'), { clearProps: 'transform,opacity,visibility' });
                gsap.set(card, { clearProps: 'transform,opacity,visibility' });
            }
        })
            .from(card, { y: 50, scale: 0.94, autoAlpha: 0, duration: 0.9 }, 0)
            .from('.contact-card__logo', { scale: 0, rotation: -90, duration: 0.7, ease: 'back.out(2)' }, 0.25)
            .from('.contact-card__name, .contact-card__country', { y: 14, autoAlpha: 0, duration: 0.5, stagger: 0.08 }, 0.4)
            .from('.contact-item', { x: -24, autoAlpha: 0, duration: 0.6, stagger: 0.12 }, 0.55)
            .from('.notice', { y: 16, autoAlpha: 0, duration: 0.6 }, '-=0.2')
            // O ícone de aviso abana um bocadinho para chamar a atenção
            .to('.notice .icon', {
                keyframes: { rotation: [0, -14, 12, -8, 6, 0] },
                duration: 0.7,
                ease: 'none',
                transformOrigin: '50% 80%'
            }, '-=0.1');
    }


    /* =====================================================
       9. RODAPÉ
       ===================================================== */
    function footer() {
        if (!document.querySelector('.footer')) return;

        gsap.timeline({
            scrollTrigger: { trigger: '.footer', start: 'top 98%', once: true },
            onComplete: function () {
                gsap.set('.footer__col, .footer__region, .footer__bottom', { clearProps: 'transform,opacity,visibility' });
            }
        })
            .from('.footer__col', { y: 24, autoAlpha: 0, duration: 0.6, stagger: 0.1 }, 0)
            .from('.footer__region, .footer__bottom', { y: 12, autoAlpha: 0, duration: 0.5, stagger: 0.1 }, '-=0.3');
    }
})();

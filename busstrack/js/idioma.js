/* =========================================================
   BUSSTRACK - idioma.js

   Escolha do idioma do site (Português / English).

   Como funciona:
   - O site está escrito em português no index.html.
   - Se a pessoa escolher inglês, este ficheiro troca cada texto
     português pela tradução do dicionário EN (mais abaixo).
   - A escolha fica guardada no browser (localStorage), por isso
     da próxima vez o site já abre no idioma escolhido.
   - Ao mudar de idioma a página recarrega no mesmo sítio: assim
     as animações (que dividem os títulos em letras) começam já
     com o texto novo.

   Para traduzir um texto novo: acrescenta uma linha ao dicionário
   EN com o texto português exatamente como está no index.html.
   Textos que não estão no dicionário ficam em português
   (por exemplo, os nomes das paragens).

   Tem de ser carregado ANTES do script.js e do animacoes.js.
   ========================================================= */

(function () {
    var root = document.documentElement;
    var KEY = 'bt-lang';
    var SCROLL_KEY = 'bt-scroll';

    // Idiomas disponíveis (código -> nome no próprio idioma)
    var LANGS = {
        pt: 'Português',
        en: 'English'
    };

    // ---------------------------------------------------------
    // Dicionário: texto em português -> texto em inglês
    // ---------------------------------------------------------
    var EN = {
        // Página (separador e partilha)
        'BussTrack é uma aplicação da PrimeTech Corporate que mostra a localização dos autocarros em tempo real, para planeares melhor as tuas deslocações.':
            'BussTrack is a PrimeTech Corporate app that shows where buses are in real time, so you can plan your trips better.',
        'Acompanha a localização dos autocarros em tempo real e planeia melhor as tuas deslocações.':
            'Follow buses in real time and plan your trips better.',

        // Navegação
        'Início': 'Home',
        'Como funciona': 'How it works',
        'Funcionalidades': 'Features',
        'Planos': 'Plans',
        'Sobre nós': 'About us',
        'Contactos': 'Contact',
        'Navegação principal': 'Main navigation',
        'Secções da página': 'Page sections',
        'Abrir menu': 'Open menu',
        'Fechar menu': 'Close menu',
        'Mudar para modo claro': 'Switch to light mode',
        'Mudar para modo noturno': 'Switch to dark mode',
        'Escolher idioma': 'Choose language',

        // 1. Início
        'TEMPO REAL': 'REAL TIME',
        'Nunca mais esperes pelo autocarro': 'Never wait for the bus',
        'sem saber': 'without knowing',
        'quando ele chegar': 'when it will arrive',
        'Com o BussTrack, podes acompanhar a localização dos autocarros em tempo real e planear melhor as tuas deslocações.':
            'With BussTrack, you can follow where buses are in real time and plan your trips better.',
        'Conhecer o BussTrack': 'Discover BussTrack',
        'Saber mais sobre a PrimeTech': 'Learn more about PrimeTech',
        'Localização em tempo real': 'Real-time location',
        'Acompanhe os autocarros': 'Track the buses',
        'Poupe tempo nas deslocações': 'Save time on your trips',

        // Ecrãs da app dentro do telemóvel
        'Linha 15 - Samora City': 'Line 15 - Samora City',
        'AO VIVO': 'LIVE',
        'Próxima paragem em': 'Next stop in',
        'Bom dia!': 'Good morning!',
        'Para onde vais?': 'Where are you going?',
        'Procurar linha ou paragem': 'Search line or stop',
        'Favoritos': 'Favourites',
        'Casa → Escola': 'Home → School',
        'Escola → Centro': 'School → Centre',
        'Paragens perto de ti': 'Stops near you',
        'Próximo autocarro': 'Next bus',
        'Chega ao': 'Arrives at',
        'A tua paragem': 'Your stop',
        'agora': 'now',
        'O autocarro 101 está a 2 min do Largo da Câmara.': 'Bus 101 is 2 min away from Largo da Câmara.',
        'Alertas': 'Alerts',
        'Avisar 2 min antes': 'Notify 2 min before',
        'Avisar 5 min antes': 'Notify 5 min before',
        'Linha 15 com atraso': 'Line 15 delayed',
        'O meu perfil': 'My profile',
        'Linhas favoritas': 'Favourite lines',
        'Sem anúncios': 'No ads',
        'Alertas ilimitados': 'Unlimited alerts',
        'Linhas': 'Lines',
        'Mapa': 'Map',
        'Perfil': 'Profile',

        // Montra (textos ao lado do telemóvel)
        'Mapa em tempo real': 'Real-time map',
        'Vê onde está o teu autocarro, atualizado ao segundo.': 'See where your bus is, updated every second.',
        'Descobre as paragens à tua volta e quanto tempo falta.': 'Find the stops around you and how long is left.',
        'Previsão de chegada': 'Arrival prediction',
        'Sabe ao minuto quando o autocarro chega à tua paragem.': 'Know to the minute when the bus reaches your stop.',
        'Notificações': 'Notifications',
        'Recebe um alerta quando o autocarro está a chegar.': 'Get an alert when the bus is about to arrive.',
        'Favoritos e Premium': 'Favourites and Premium',
        'Guarda as tuas linhas e desbloqueia a experiência completa.': 'Save your lines and unlock the full experience.',
        'Nunca mais esperes': 'Never wait again',
        'sem saber.': 'without knowing.',
        'Paragens': 'Stops',
        'Chegada': 'Arrival',

        // 2. BussTrack
        'O nosso produto': 'Our product',
        'O que é o BussTrack?': 'What is BussTrack?',
        'O BussTrack é uma aplicação móvel que permite aos utilizadores acompanhar a localização dos autocarros em tempo real através de um mapa interativo.':
            'BussTrack is a mobile app that lets users follow where buses are in real time on an interactive map.',
        'O problema': 'The problem',
        'Atualmente, muitas pessoas são obrigadas a esperar longos períodos nas paragens sem saber exatamente quando o autocarro irá chegar. Um problema diário que afeta milhares de utilizadores.':
            'Today, many people have to wait a long time at bus stops without knowing exactly when the bus will arrive. A daily problem that affects thousands of users.',
        'A Nossa solução': 'Our solution',
        'Esperas longas nas paragens': 'Long waits at bus stops',
        'Sem saber quando o autocarro chega': "Not knowing when the bus will arrive",
        'Tempo perdido todos os dias': 'Time lost every day',
        'Um problema que afeta milhares de pessoas': 'A problem that affects thousands of people',
        'Ver a localização dos autocarros no mapa': 'See where the buses are on the map',
        'Acompanhar o percurso em tempo real': 'Follow the route in real time',
        'Consultar as paragens disponíveis': 'Check the available stops',
        'Saber quando o autocarro se aproxima': 'Know when the bus is getting close',
        'Gerir melhor o seu tempo': 'Manage your time better',
        'Evitar esperas desnecessárias': 'Avoid unnecessary waiting',
        'Aplicação BussTrack com mapa de autocarros em tempo real': 'BussTrack app with a real-time bus map',

        // 3. Como funciona
        'Três Passos Simples': 'Three Simple Steps',
        'Começar a usar o BussTrack é fácil e intuitivo.': 'Getting started with BussTrack is easy and intuitive.',
        'Em poucos segundos tens toda a informação que precisas.': 'In a few seconds you have all the information you need.',
        'Abrir a aplicação': 'Open the app',
        'O utilizador abre o BussTrack no seu dispositivo móvel. Interface simples e intuitiva, disponível em qualquer smartphone.':
            'The user opens BussTrack on their mobile device. A simple, intuitive interface, available on any smartphone.',
        'Consultar o Mapa': 'Check the Map',
        'O utilizador vê os autocarros e as suas localizações atualizadas em tempo real no mapa interativo.':
            'The user sees the buses and their locations, updated in real time, on the interactive map.',
        'Planear a Deslocação': 'Plan the Trip',
        'Com essa informação, o utilizador decide quando deve sair de casa e dirigir-se à paragem. Sem esperas desnecessárias.':
            'With that information, the user decides when to leave home and head to the stop. No unnecessary waiting.',

        // 4. Funcionalidades
        'Tudo o que precisas numa só app': 'Everything you need in one app',
        'Acompanhe a localização dos autocarros através do mapa com atualizações ao segundo.':
            'Follow where the buses are on the map, with updates every second.',
        'Mapa interativo': 'Interactive map',
        'Consulte os autocarros e as paragens disponíveis de forma visual e intuitiva.':
            'Check the buses and available stops in a visual, intuitive way.',
        'Informação sobre percursos': 'Route information',
        'Veja os percursos completos realizados pelos autocarros e planeie melhor.':
            'See the full routes the buses take and plan better.',
        'Melhor gestão do tempo': 'Better time management',
        'Evite chegar demasiado cedo à paragem e esperar desnecessariamente.':
            'Avoid getting to the stop too early and waiting for nothing.',
        'Receba alertas quando o autocarro se aproxima da sua paragem.':
            'Get alerts when the bus is getting close to your stop.',
        'Histórico de viagens': 'Trip history',
        'Toca numa funcionalidade para ver o que faz': 'Tap a feature to see what it does',
        'Consulte as suas deslocações anteriores e padrões de utilização.':
            'Look back at your previous trips and usage patterns.',

        // 5. Planos
        'Escolhe o plano certo para ti': 'Choose the right plan for you',
        'Começa gratuitamente e passa para o Premium quando': 'Start for free and move to Premium whenever',
        'quiseres desbloquear toda a experiência BussTrack.': 'you want to unlock the full BussTrack experience.',
        'Gratuito': 'Free',
        '/Mês': '/Month',
        'Para quem quer experimentar o BussTrack.': 'For those who want to try BussTrack.',
        'Consulta de paragens': 'Stop lookup',
        'Anúncios': 'Ads',
        'Atualização da localização': 'Location updates',
        'Paragens favoritas': 'Favourite stops',
        'Suporte': 'Support',
        'Experimente Já!': 'Try it now!',
        'Para quem quer a experiência completa.': 'For those who want the full experience.',
        'Compre Já!': 'Buy now!',
        'Recomendado': 'Recommended',

        // 6. Sobre nós
        'Por trás do BussTrack está a': 'Behind BussTrack is',
        'Visitar o site da empresa': 'Visit the company website',

        // Rodapé
        'Rodapé': 'Footer',
        'Acompanha os autocarros em tempo real e planeia melhor as tuas deslocações. Uma aplicação da PrimeTech Corporate.':
            'Follow buses in real time and plan your trips better. An app by PrimeTech Corporate.',
        'O que é o BussTrack': 'What is BussTrack',
        'Plano Gratuito': 'Free plan',
        'Plano Premium': 'Premium plan',
        'Comparar planos': 'Compare plans',
        'Empresa': 'Company',
        'Os nossos produtos': 'Our products',
        'Livro de Reclamações': 'Complaints Book',
        'Redes sociais em breve': 'Social media coming soon',
        'Contactos da empresa': 'Company contacts',
        '© 2026 PrimeTech Corporate. Todos os direitos reservados.': '© 2026 PrimeTech Corporate. All rights reserved.',
        'Detalhes da empresa': 'Company details',
        'Voltar ao topo ↑': 'Back to top ↑',

        // Conta (botão da barra de cima e página login.html)
        'Entrar': 'Sign in',
        'Olá,': 'Hi,',
        'Entra na tua conta BussTrack ou cria uma conta nova.': 'Sign in to your BussTrack account or create a new one.',
        'Voltar ao site': 'Back to the site',
        'A tua conta BussTrack': 'Your BussTrack account',
        'As tuas linhas, sempre à mão': 'Your lines, always at hand',
        'Com uma conta, o BussTrack lembra-se do que usas todos os dias.':
            'With an account, BussTrack remembers what you use every day.',
        'Linhas e paragens favoritas': 'Favourite lines and stops',
        'Abres a app e já estão lá.': 'Open the app and they are already there.',
        'Alertas de chegada': 'Arrival alerts',
        'Um aviso quando o teu autocarro está perto.': 'A heads-up when your bus is close.',
        'Vê por onde andaste e quanto tempo poupaste.': 'See where you have been and how much time you saved.',
        'Premium quando quiseres': 'Premium whenever you want',
        'Sem anúncios e com alertas ilimitados.': 'No ads and unlimited alerts.',
        'Entrar ou criar conta': 'Sign in or create an account',
        'Criar conta': 'Create account',
        'Nome': 'Name',
        'Palavra-passe': 'Password',
        'Mostrar palavra-passe': 'Show password',
        'Esconder palavra-passe': 'Hide password',
        'Pelo menos 8 caracteres.': 'At least 8 characters.',
        'Plano': 'Plan',
        '0€/Mês': '€0/month',
        '2,99€/Mês': '€2.99/month',
        'Ainda não tens conta?': "Don't have an account yet?",
        'Cria uma agora': 'Create one now',
        'Já tens conta?': 'Already have an account?',
        'Entra aqui': 'Sign in here',
        'Tens sessão iniciada com': "You're signed in as",
        'Ir para o BussTrack': 'Go to BussTrack',
        'Terminar sessão': 'Sign out',
        'Sessão terminada.': 'Signed out.',
        'Escreve o teu nome.': 'Enter your name.',
        'Escreve o teu email.': 'Enter your email.',
        'Este email não parece certo. Exemplo: nome@email.com': "This email doesn't look right. Example: name@email.com",
        'Escreve a palavra-passe.': 'Enter your password.',
        'A palavra-passe precisa de pelo menos 8 caracteres.': 'The password needs at least 8 characters.',
        'Já existe uma conta com este email. Entra com ele.': 'There is already an account with this email. Sign in with it.',
        'Este browser não deixa guardar dados (modo privado?). Tenta noutra janela.':
            "This browser won't let the site save data (private mode?). Try another window.",

        // Contas no servidor (Supabase), redefinir.html e app.html
        "Esqueci-me da palavra-passe": "I forgot my password",
        "Escreve o email da tua conta.": "Enter the email of your account.",
        "Se houver uma conta com este email, enviámos um link para escolheres uma palavra-passe nova.": "If there is an account with this email, we've sent a link to choose a new password.",
        "Email ou palavra-passe errados.": "Wrong email or password.",
        "Demasiadas tentativas. Espera um minuto e tenta outra vez.": "Too many attempts. Wait a minute and try again.",
        "Sem ligação. Verifica a internet e tenta outra vez.": "No connection. Check your internet and try again.",
        "Não foi possível. Tenta outra vez daqui a pouco.": "That didn't work. Try again in a moment.",
        "Premium · experiência até": "Premium · trial until",
        "Abrir na app": "Open in the app",
        "Ter a app BussTrack no telemóvel": "Get the BussTrack app on your phone",
        "Apagar conta": "Delete account",
        "Apagar a conta? As tuas favoritas também são apagadas. Não dá para desfazer.": "Delete your account? Your favourites are deleted too. This cannot be undone.",
        "Conta apagada.": "Account deleted.",
        "Nova palavra-passe": "New password",
        "Escolhe uma palavra-passe nova para a tua conta BussTrack.": "Choose a new password for your BussTrack account.",
        "Palavra-passe nova": "New password",
        "Repete a palavra-passe": "Repeat the password",
        "Guardar palavra-passe": "Save password",
        "A verificar o link...": "Checking the link...",
        "Ir para o login": "Go to sign in",
        "Este link já expirou ou já foi usado. No login, carrega outra vez em \"Esqueci-me da palavra-passe\".": "This link has expired or was already used. On the sign-in page, press \"I forgot my password\" again.",
        "As duas palavras-passe não são iguais.": "The two passwords don't match.",
        "Essa já é a tua palavra-passe. Escolhe outra.": "That is already your password. Choose another one.",
        "Palavra-passe mudada. Já podes entrar com ela.": "Password changed. You can now sign in with it.",
        "A app BussTrack para Android.": "The BussTrack app for Android.",
        "A app BussTrack ainda não está na Google Play": "The BussTrack app isn't on Google Play yet",
        "A app está a ser feita. Quando estiver na Google Play, o link aparece aqui.": "The app is being built. When it's on Google Play, the link will appear here.",
        "Até lá, a tua conta funciona neste site: as tuas linhas favoritas ficam guardadas nela.": "Until then, your account works on this website: your favourite lines are saved in it.",
        "Voltar ao BussTrack": "Back to BussTrack"
    };

    var DICTS = { en: EN };


    // ---------------------------------------------------------
    // Idioma atual: o que ficou guardado, senão português
    // ---------------------------------------------------------
    function savedLang() {
        try { return localStorage.getItem(KEY); } catch (e) { return null; }
    }

    var lang = savedLang();
    if (!LANGS[lang]) lang = 'pt';
    var dict = DICTS[lang] || null;

    // Traduz um texto (se não houver tradução, fica igual).
    // Também é usada pelos outros ficheiros: window.BT_t('Abrir menu')
    function t(text) {
        if (!dict || !text) return text;
        var key = text.replace(/\s+/g, ' ').trim();
        if (!dict.hasOwnProperty(key)) return text;
        // Mantém os espaços que estavam antes e depois do texto
        var before = text.match(/^\s*/)[0];
        var after = text.match(/\s*$/)[0];
        return before + dict[key] + after;
    }
    window.BT_t = t;
    window.BT_lang = lang;


    // ---------------------------------------------------------
    // Traduz a página inteira (só se não for português)
    // ---------------------------------------------------------
    function translatePage() {
        root.setAttribute('lang', lang === 'pt' ? 'pt-PT' : lang);
        if (!dict) return;

        // Textos visíveis (cada bocado de texto entre etiquetas)
        var walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT, {
            acceptNode: function (node) {
                var parent = node.parentNode && node.parentNode.nodeName;
                if (parent === 'SCRIPT' || parent === 'STYLE') return NodeFilter.FILTER_REJECT;
                return node.nodeValue.trim() ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_SKIP;
            }
        });
        var nodes = [];
        while (walker.nextNode()) nodes.push(walker.currentNode);
        nodes.forEach(function (node) { node.nodeValue = t(node.nodeValue); });

        // Textos escondidos em atributos (leitores de ecrã, imagens, pontos laterais)
        ['aria-label', 'data-label', 'alt', 'title'].forEach(function (attr) {
            document.querySelectorAll('[' + attr + ']').forEach(function (el) {
                el.setAttribute(attr, t(el.getAttribute(attr)));
            });
        });

        // Descrição da página (motores de busca e partilha)
        document.querySelectorAll('meta[name="description"], meta[property="og:description"]').forEach(function (m) {
            m.setAttribute('content', t(m.getAttribute('content')));
        });
        var ogLocale = document.querySelector('meta[property="og:locale"]');
        if (ogLocale && lang === 'en') ogLocale.setAttribute('content', 'en_GB');
    }

    translatePage();


    // ---------------------------------------------------------
    // Menu de escolha do idioma (botão com o globo na barra de cima)
    // ---------------------------------------------------------
    var box = document.querySelector('.lang');
    if (!box) return;
    var btn = box.querySelector('.lang__btn');
    var menu = box.querySelector('.lang__menu');
    var current = box.querySelector('.lang__current');

    if (current) current.textContent = lang.toUpperCase();

    // Uma opção por idioma
    Object.keys(LANGS).forEach(function (code) {
        var li = document.createElement('li');
        var opt = document.createElement('button');
        opt.type = 'button';
        opt.className = 'lang__option';
        opt.setAttribute('role', 'menuitemradio');
        opt.setAttribute('aria-checked', code === lang ? 'true' : 'false');
        opt.setAttribute('lang', code);
        opt.innerHTML = '<span class="lang__code">' + code.toUpperCase() + '</span>' + LANGS[code];
        opt.addEventListener('click', function () { choose(code); });
        li.appendChild(opt);
        menu.appendChild(li);
    });

    function setOpen(open) {
        box.classList.toggle('is-open', open);
        btn.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (open) {
            var active = menu.querySelector('[aria-checked="true"]');
            if (active) active.focus();
        }
    }

    btn.addEventListener('click', function (e) {
        e.stopPropagation();
        setOpen(!box.classList.contains('is-open'));
    });
    document.addEventListener('click', function (e) {
        if (!box.contains(e.target)) setOpen(false);
    });
    box.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') { setOpen(false); btn.focus(); }
    });

    // Guarda o idioma e recarrega a página no mesmo sítio
    function choose(code) {
        setOpen(false);
        if (code === lang) return;
        try { localStorage.setItem(KEY, code); } catch (e) { /* sem localStorage: só esta vez */ }

        var s = window.ScrollSmoother && ScrollSmoother.get();
        var y = s ? s.scrollTop() : window.scrollY;
        try { sessionStorage.setItem(SCROLL_KEY, String(Math.round(y))); } catch (e) { /* ignora */ }
        // O browser não repõe o scroll sozinho: é o animacoes.js que o faz,
        // depois de as animações estarem prontas (senão a montra ficava desalinhada)
        if ('scrollRestoration' in history) history.scrollRestoration = 'manual';

        // Pequeno desvanecer antes de recarregar
        root.classList.add('is-switching-lang');
        setTimeout(function () { location.reload(); }, 220);
    }
})();

/* =========================================================
   BUSSTRACK - conta.js

   Início de sessão e criação de conta (página entrar.html)
   e o botão da conta na barra de cima (index.html).

   IMPORTANTE - é uma DEMONSTRAÇÃO:
   O site está no GitHub Pages, que só serve ficheiros (não há
   servidor). Por isso as contas ficam guardadas no próprio
   browser (localStorage) e não noutro computador:
     - uma conta criada num browser não existe noutro;
     - quem tiver acesso ao browser consegue ver os dados.
   A palavra-passe não é guardada tal como foi escrita: guarda-se
   um "hash" (SHA-256 com sal), mas isto não substitui um servidor.
   Para contas a sério, troca as funções da secção "Guardar
   contas" por um serviço como o Firebase Authentication ou
   o Supabase.

   Tem de ser carregado DEPOIS do idioma.js (usa window.BT_t).
   ========================================================= */

(function () {
    var t = window.BT_t || function (s) { return s; };
    var ACCOUNTS_KEY = 'bt-contas';
    var SESSION_KEY = 'bt-sessao';
    var MIN_PASS = 8;


    /* -----------------------------------------------------
       Guardar contas (localStorage)
       ----------------------------------------------------- */
    function read(key, fallback) {
        try {
            var raw = localStorage.getItem(key);
            return raw ? JSON.parse(raw) : fallback;
        } catch (e) {
            return fallback;
        }
    }

    function write(key, value) {
        try {
            localStorage.setItem(key, JSON.stringify(value));
            return true;
        } catch (e) {
            return false;      // modo privado ou armazenamento bloqueado
        }
    }

    function getAccounts() { return read(ACCOUNTS_KEY, {}); }
    function getSession() { return read(SESSION_KEY, null); }

    function startSession(account) {
        return write(SESSION_KEY, { nome: account.nome, email: account.email, plano: account.plano });
    }

    function endSession() {
        try { localStorage.removeItem(SESSION_KEY); } catch (e) { /* ignora */ }
    }

    // Sal aleatório (um por conta), em texto hexadecimal
    function newSalt() {
        var bytes = new Uint8Array(16);
        if (window.crypto && crypto.getRandomValues) crypto.getRandomValues(bytes);
        else for (var i = 0; i < bytes.length; i++) bytes[i] = Math.floor(Math.random() * 256);
        return toHex(bytes);
    }

    function toHex(bytes) {
        return Array.prototype.map.call(bytes, function (b) {
            return ('0' + b.toString(16)).slice(-2);
        }).join('');
    }

    // SHA-256 da palavra-passe com o sal (devolve uma Promise com o texto hexadecimal).
    // Sem crypto.subtle (por exemplo, ao abrir o ficheiro diretamente),
    // usa uma mistura simples só para não guardar a palavra-passe tal e qual.
    function hashPass(pass, salt) {
        var text = salt + ':' + pass;
        if (window.crypto && crypto.subtle && window.TextEncoder) {
            return crypto.subtle.digest('SHA-256', new TextEncoder().encode(text))
                .then(function (buf) { return toHex(new Uint8Array(buf)); });
        }
        var h = 5381;
        for (var i = 0; i < text.length; i++) h = ((h << 5) + h + text.charCodeAt(i)) | 0;
        return Promise.resolve('fb-' + (h >>> 0).toString(16));
    }

    function normalEmail(email) {
        return String(email || '').trim().toLowerCase();
    }

    // Primeiro nome (para "Olá, Ana")
    function firstName(nome) {
        return String(nome || '').trim().split(/\s+/)[0] || '';
    }


    /* -----------------------------------------------------
       Botão da conta na barra de cima (index.html)
       "Entrar" sem sessão; "Olá, Ana" com sessão.
       ----------------------------------------------------- */
    var accountLink = document.querySelector('.nav-account');
    if (accountLink) {
        var session = getSession();
        var label = accountLink.querySelector('.nav-account__label');
        if (session && label) {
            label.textContent = t('Olá,') + ' ' + firstName(session.nome);
            accountLink.classList.add('is-signed-in');
        }
    }


    /* -----------------------------------------------------
       Página entrar.html
       ----------------------------------------------------- */
    var form = document.getElementById('auth-form');
    if (!form) return;

    var card = document.querySelector('.auth-card');
    var tabs = Array.prototype.slice.call(document.querySelectorAll('.auth-tabs__tab'));
    var done = document.querySelector('.auth-done');
    var status = form.querySelector('.auth-form__status');
    var submit = form.querySelector('.auth-form__submit');
    var fields = {
        nome: document.getElementById('f-nome'),
        email: document.getElementById('f-email'),
        pass: document.getElementById('f-pass')
    };
    var mode = 'entrar';


    // ---- Separadores: Entrar / Criar conta ----
    function setMode(next, focus) {
        mode = next;
        card.setAttribute('data-mode', mode);

        tabs.forEach(function (tab) {
            var on = tab.getAttribute('data-mode') === mode;
            tab.setAttribute('aria-selected', on ? 'true' : 'false');
            tab.tabIndex = on ? 0 : -1;
            if (on) form.setAttribute('aria-labelledby', tab.id);
        });

        // Mostra só o que pertence a este modo
        form.querySelectorAll('[data-only]').forEach(function (el) {
            el.hidden = el.getAttribute('data-only') !== mode;
        });

        fields.pass.setAttribute('autocomplete', mode === 'criar' ? 'new-password' : 'current-password');
        clearErrors();

        if (focus) (mode === 'criar' ? fields.nome : fields.email).focus();
    }

    tabs.forEach(function (tab, i) {
        tab.addEventListener('click', function () { setMode(tab.getAttribute('data-mode'), true); });

        // Setas esquerda/direita mudam de separador (como manda o padrão "tabs")
        tab.addEventListener('keydown', function (e) {
            if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
            e.preventDefault();
            var next = tabs[(i + (e.key === 'ArrowRight' ? 1 : -1) + tabs.length) % tabs.length];
            setMode(next.getAttribute('data-mode'), false);
            next.focus();
        });
    });

    form.querySelectorAll('[data-go]').forEach(function (btn) {
        btn.addEventListener('click', function () { setMode(btn.getAttribute('data-go'), true); });
    });


    // ---- Mostrar / esconder a palavra-passe ----
    var eye = form.querySelector('.field__eye');
    eye.addEventListener('click', function () {
        var show = fields.pass.type === 'password';
        fields.pass.type = show ? 'text' : 'password';
        eye.setAttribute('aria-pressed', show ? 'true' : 'false');
        eye.setAttribute('aria-label', t(show ? 'Esconder palavra-passe' : 'Mostrar palavra-passe'));
        fields.pass.focus();
    });


    // ---- Mensagens de erro ----
    function setError(name, message) {
        var input = fields[name];
        var box = document.getElementById('f-' + name + '-erro');
        if (box) box.textContent = message ? t(message) : '';
        if (input) input.setAttribute('aria-invalid', message ? 'true' : 'false');
    }

    function clearErrors() {
        Object.keys(fields).forEach(function (name) { setError(name, ''); });
        status.textContent = '';
        status.className = 'auth-form__status';
    }

    function showStatus(message, kind) {
        status.textContent = t(message);
        status.className = 'auth-form__status' + (kind ? ' is-' + kind : '');
    }

    // Ao escrever outra vez num campo, o erro dele desaparece
    Object.keys(fields).forEach(function (name) {
        fields[name].addEventListener('input', function () { setError(name, ''); });
    });

    function validate() {
        var ok = true;
        var first = null;

        function fail(name, message) {
            setError(name, message);
            if (!first) first = fields[name];
            ok = false;
        }

        if (mode === 'criar' && !fields.nome.value.trim()) {
            fail('nome', 'Escreve o teu nome.');
        }

        var email = fields.email.value.trim();
        if (!email) fail('email', 'Escreve o teu email.');
        else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) fail('email', 'Este email não parece certo. Exemplo: nome@email.com');

        var pass = fields.pass.value;
        if (!pass) fail('pass', 'Escreve a palavra-passe.');
        else if (mode === 'criar' && pass.length < MIN_PASS) fail('pass', 'A palavra-passe precisa de pelo menos 8 caracteres.');

        if (first) first.focus();
        return ok;
    }


    // ---- Entrar / criar conta ----
    form.addEventListener('submit', function (e) {
        e.preventDefault();
        clearErrors();
        if (!validate()) return;

        var email = normalEmail(fields.email.value);
        var pass = fields.pass.value;
        var accounts = getAccounts();
        submit.disabled = true;

        var action = mode === 'criar' ? createAccount(accounts, email, pass) : signIn(accounts, email, pass);
        action.then(function () { submit.disabled = false; }, function () { submit.disabled = false; });
    });

    function createAccount(accounts, email, pass) {
        if (accounts[email]) {
            setError('email', 'Já existe uma conta com este email. Entra com ele.');
            fields.email.focus();
            return Promise.resolve();
        }

        var salt = newSalt();
        var planInput = form.querySelector('input[name="plano"]:checked');

        return hashPass(pass, salt).then(function (hash) {
            var account = {
                nome: fields.nome.value.trim(),
                email: email,
                plano: planInput ? planInput.value : 'gratuito',
                sal: salt,
                hash: hash,
                criada: new Date().toISOString()
            };
            accounts[email] = account;

            if (!write(ACCOUNTS_KEY, accounts) || !startSession(account)) {
                showStatus('Este browser não deixa guardar dados (modo privado?). Tenta noutra janela.', 'error');
                return;
            }
            showDone();
        });
    }

    function signIn(accounts, email, pass) {
        var account = accounts[email];
        if (!account) {
            setError('email', 'Não há nenhuma conta com este email. Cria uma conta primeiro.');
            fields.email.focus();
            return Promise.resolve();
        }

        return hashPass(pass, account.sal).then(function (hash) {
            if (hash !== account.hash) {
                setError('pass', 'Palavra-passe errada. Tenta outra vez.');
                fields.pass.select();
                return;
            }
            if (!startSession(account)) {
                showStatus('Este browser não deixa guardar dados (modo privado?). Tenta noutra janela.', 'error');
                return;
            }
            showDone();
        });
    }


    // ---- Sessão iniciada ----
    function showDone() {
        var session = getSession();
        if (!session) return;

        card.querySelector('.auth-tabs').hidden = true;
        form.hidden = true;
        done.hidden = false;

        done.querySelector('.auth-done__name').textContent = firstName(session.nome);
        done.querySelector('.auth-done__email').textContent = session.email;
        var badge = done.querySelector('.auth-done__badge');
        badge.textContent = t(session.plano === 'premium' ? 'Plano Premium' : 'Plano Gratuito');
        badge.classList.toggle('is-premium', session.plano === 'premium');

        done.querySelector('.auth-done__go').focus();
    }

    done.querySelector('.auth-done__out').addEventListener('click', function () {
        endSession();
        done.hidden = true;
        card.querySelector('.auth-tabs').hidden = false;
        form.hidden = false;
        form.reset();
        setMode('entrar', true);
        showStatus('Sessão terminada.', 'ok');
    });


    // ---- Arranque ----
    // Links como entrar.html?modo=criar&plano=premium (botões dos planos)
    var params = new URLSearchParams(location.search);
    var plan = params.get('plano');
    if (plan === 'premium' || plan === 'gratuito') {
        var radio = form.querySelector('input[name="plano"][value="' + plan + '"]');
        if (radio) radio.checked = true;
    }

    setMode(params.get('modo') === 'criar' ? 'criar' : 'entrar', false);
    if (getSession()) showDone();
})();

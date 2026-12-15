/* =========================================================
   BUSSTRACK - conta.js

   Início de sessão e criação de conta (página login.html)
   e o botão da conta na barra de cima (index.html).

   As contas estão no servidor do BussTrack (Supabase Auth,
   ver js/supabase.js): são as mesmas no site e na app.
   A palavra-passe vai só para o Supabase (por HTTPS); o site
   não a guarda em lado nenhum.

   "Abrir na app" (só em telemóveis Android): pede ao servidor
   um código que vale 60 segundos e uma só vez, e abre a app
   com ele (busstrack://entrar?codigo=...). A app troca-o por
   uma sessão dela, por isso sair num lado não tira a sessão
   do outro.

   Tem de ser carregado DEPOIS do idioma.js (usa window.BT_t)
   e do supabase.js (usa window.btSupabase).
   ========================================================= */

(function () {
    var t = window.BT_t || function (s) { return s; };
    var sb = window.btSupabase || null;
    var MIN_PASS = 8;
    var CODE_REFRESH_MS = 45000;      // os códigos valem 60 s
    var isAndroid = /Android/i.test(navigator.userAgent);


    /* -----------------------------------------------------
       Servidor (Supabase)
       ----------------------------------------------------- */

    // Erros do Supabase -> texto para a pessoa (iguais aos da app)
    function errorText(err) {
        if (!navigator.onLine || !err || err.name === 'AuthRetryableFetchError' || err.status === 0) {
            return 'Sem ligação. Verifica a internet e tenta outra vez.';
        }
        switch (err.code) {
            case 'user_already_exists':
            case 'email_exists':
                return 'Já existe uma conta com este email. Entra com ele.';
            case 'invalid_credentials':
                return 'Email ou palavra-passe errados.';
            case 'weak_password':
                return 'A palavra-passe precisa de pelo menos 8 caracteres.';
            case 'over_email_send_rate_limit':
            case 'over_request_rate_limit':
                return 'Demasiadas tentativas. Espera um minuto e tenta outra vez.';
            case 'email_address_invalid':
                return 'Este email não parece certo. Exemplo: nome@email.com';
            default:
                return 'Não foi possível. Tenta outra vez daqui a pouco.';
        }
    }

    // O perfil de quem tem sessão: { nome, plano, experiencia_ate, cargo } ou null
    function readProfile() {
        if (!sb) return Promise.resolve(null);
        return sb.auth.getSession().then(function (r) {
            if (!r.data.session) return null;
            return sb.rpc('meu_perfil').then(function (p) {
                var row = p.data && p.data[0];
                var meta = r.data.session.user.user_metadata || {};
                return {
                    nome: row ? row.nome : (meta.nome || ''),
                    plano: row ? row.plano : 'gratuito',
                    experiencia_ate: row ? row.experiencia_ate : null,
                    // Cargo na PrimeTech (ex.: "CEO"); só o servidor o dá
                    cargo: row && row.cargo ? String(row.cargo).trim() : '',
                    email: r.data.session.user.email
                };
            });
        }).catch(function () { return null; });
    }

    // Primeiro nome (para "Olá, Ana")
    function firstName(nome) {
        return String(nome || '').trim().split(/\s+/)[0] || '';
    }

    // "Plano Gratuito", "Plano Premium" ou "Premium · experiência até 18/12"
    function planText(profile) {
        if (profile.plano !== 'premium') return t('Plano Gratuito');
        if (profile.experiencia_ate && new Date(profile.experiencia_ate) > new Date()) {
            var d = new Date(profile.experiencia_ate);
            var dd = ('0' + d.getDate()).slice(-2) + '/' + ('0' + (d.getMonth() + 1)).slice(-2);
            return t('Premium · experiência até') + ' ' + dd;
        }
        return t('Plano Premium');
    }


    /* -----------------------------------------------------
       Botão da conta na barra de cima (index.html)
       "Entrar" sem sessão; "Olá, Ana" com sessão.
       ----------------------------------------------------- */
    var accountLink = document.querySelector('.nav-account');
    if (accountLink) {
        readProfile().then(function (profile) {
            var label = accountLink.querySelector('.nav-account__label');
            if (profile && label) {
                label.textContent = t('Olá,') + ' ' + firstName(profile.nome);
                accountLink.classList.add('is-signed-in');
                if (profile.cargo) {
                    // Selo vermelho com o cargo (no telemóvel fica só um ponto vermelho)
                    var role = document.createElement('span');
                    role.className = 'nav-account__role';
                    role.textContent = profile.cargo;
                    accountLink.appendChild(role);
                    accountLink.classList.add('has-role');
                    accountLink.setAttribute('aria-label', label.textContent + ' (' + profile.cargo + ')');
                }
                // O CEO vai direto ao painel (ceo.html tem o link para a conta)
                if (profile.cargo === 'CEO') accountLink.href = 'ceo.html';
            }
        });
    }


    /* -----------------------------------------------------
       Página login.html
       ----------------------------------------------------- */
    var form = document.getElementById('auth-form');
    if (!form) return;

    var card = document.querySelector('.auth-card');
    var tabs = Array.prototype.slice.call(document.querySelectorAll('.auth-tabs__tab'));
    var done = document.querySelector('.auth-done');
    var status = form.querySelector('.auth-form__status');
    var submit = form.querySelector('.auth-form__submit');
    var forgot = form.querySelector('.auth-form__forgot-btn');
    var openApp = done.querySelector('.auth-done__app');
    var getApp = done.querySelector('.auth-done__get-app');
    var fields = {
        nome: document.getElementById('f-nome'),
        email: document.getElementById('f-email'),
        pass: document.getElementById('f-pass')
    };
    var mode = 'login';
    var codeTimer = null;


    // ---- Separadores: Login / Criar conta ----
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

    function emailError(email) {
        if (!email) return 'Escreve o teu email.';
        if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return 'Este email não parece certo. Exemplo: nome@email.com';
        return '';
    }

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

        var bad = emailError(fields.email.value.trim());
        if (bad) fail('email', bad);

        var pass = fields.pass.value;
        if (!pass) fail('pass', 'Escreve a palavra-passe.');
        else if (mode === 'criar' && pass.length < MIN_PASS) fail('pass', 'A palavra-passe precisa de pelo menos 8 caracteres.');

        if (first) first.focus();
        return ok;
    }

    // Mostra o erro do servidor junto do campo certo
    function showServerError(err) {
        var text = errorText(err);
        if (err && (err.code === 'user_already_exists' || err.code === 'email_exists' || err.code === 'email_address_invalid')) {
            setError('email', text);
            fields.email.focus();
        } else if (err && (err.code === 'invalid_credentials' || err.code === 'weak_password')) {
            setError('pass', text);
            fields.pass.select();
        } else {
            showStatus(text, 'error');
        }
    }


    // ---- Login / criar conta ----
    form.addEventListener('submit', function (e) {
        e.preventDefault();
        clearErrors();
        if (!validate()) return;
        if (!sb) { showStatus('Sem ligação. Verifica a internet e tenta outra vez.', 'error'); return; }

        var email = fields.email.value.trim().toLowerCase();
        var pass = fields.pass.value;
        submit.disabled = true;

        var action;
        if (mode === 'criar') {
            var planInput = form.querySelector('input[name="plano"]:checked');
            action = sb.auth.signUp({
                email: email,
                password: pass,
                options: { data: { nome: fields.nome.value.trim(), plano: planInput ? planInput.value : 'gratuito' } }
            });
        } else {
            action = sb.auth.signInWithPassword({ email: email, password: pass });
        }

        action.then(function (r) {
            submit.disabled = false;
            if (r.error) { showServerError(r.error); return; }
            if (!r.data.session) {
                // Só acontece se o servidor pedir confirmação do email (no BussTrack está desligada)
                showStatus('Não foi possível. Tenta outra vez daqui a pouco.', 'error');
                return;
            }
            showDone();
        }, function (err) {
            submit.disabled = false;
            showServerError(err);
        });
    });


    // ---- Esqueci-me da palavra-passe ----
    forgot.addEventListener('click', function () {
        clearErrors();
        var email = fields.email.value.trim().toLowerCase();
        var bad = emailError(email);
        if (bad) {
            setError('email', bad === 'Escreve o teu email.' ? 'Escreve o email da tua conta.' : bad);
            fields.email.focus();
            return;
        }
        if (!sb) { showStatus('Sem ligação. Verifica a internet e tenta outra vez.', 'error'); return; }

        forgot.disabled = true;
        sb.auth.resetPasswordForEmail(email, { redirectTo: window.BT_SITE_URL + 'redefinir.html' })
            .then(function (r) {
                forgot.disabled = false;
                if (r.error) { showStatus(errorText(r.error), 'error'); return; }
                // Não diz se a conta existe (assim ninguém descobre que emails têm conta)
                showStatus('Se houver uma conta com este email, enviámos um link para escolheres uma palavra-passe nova.', 'ok');
            }, function (err) {
                forgot.disabled = false;
                showStatus(errorText(err), 'error');
            });
    });


    // ---- Sessão iniciada ----
    function showDone() {
        readProfile().then(function (profile) {
            if (!profile) return;

            card.querySelector('.auth-tabs').hidden = true;
            form.hidden = true;
            done.hidden = false;

            done.querySelector('.auth-done__name').textContent = firstName(profile.nome);
            done.querySelector('.auth-done__email').textContent = profile.email;
            var badge = done.querySelector('.auth-done__badge');
            badge.textContent = planText(profile);
            badge.classList.toggle('is-premium', profile.plano === 'premium');

            var role = done.querySelector('.auth-done__role');
            role.hidden = !profile.cargo;
            done.classList.toggle('has-role', !!profile.cargo);
            if (profile.cargo) {
                role.querySelector('.role-badge__text').textContent = profile.cargo + ' · PrimeTech Corporate';
            }

            done.querySelector('.auth-done__ceo').hidden = profile.cargo !== 'CEO';

            openApp.hidden = !isAndroid;
            getApp.hidden = isAndroid;
            if (isAndroid) refreshAppLink();

            done.querySelector('.auth-done__go').focus();
        });
    }

    function showForm(message, kind) {
        stopAppLink();
        done.hidden = true;
        card.querySelector('.auth-tabs').hidden = false;
        form.hidden = false;
        form.reset();
        setMode('login', true);
        if (message) showStatus(message, kind);
    }


    // ---- Abrir na app (Android) ----
    // O link leva um código novo; renova-se antes dos 60 s em que vale.
    function refreshAppLink() {
        stopAppLink();
        if (document.hidden || done.hidden) return;
        sb.rpc('criar_codigo_app').then(function (r) {
            if (r.error || typeof r.data !== 'string') {
                openApp.removeAttribute('href');
                openApp.setAttribute('aria-disabled', 'true');
            } else {
                openApp.href = 'intent://entrar?codigo=' + encodeURIComponent(r.data)
                    + '#Intent;scheme=busstrack;package=com.primetech.busstrack;'
                    + 'S.browser_fallback_url=' + encodeURIComponent(window.BT_SITE_URL + 'app.html') + ';end';
                openApp.removeAttribute('aria-disabled');
            }
            codeTimer = setTimeout(refreshAppLink, CODE_REFRESH_MS);
        });
    }

    function stopAppLink() {
        if (codeTimer) clearTimeout(codeTimer);
        codeTimer = null;
    }

    // Ao voltar ao separador, o código antigo pode já ter expirado
    document.addEventListener('visibilitychange', function () {
        if (!document.hidden && isAndroid && !done.hidden) refreshAppLink();
    });

    // Depois de usar o link, o código já não serve: pede outro para a próxima vez
    openApp.addEventListener('click', function () {
        setTimeout(refreshAppLink, 1500);
    });


    // ---- Terminar sessão (só neste browser) ----
    done.querySelector('.auth-done__out').addEventListener('click', function () {
        sb.auth.signOut({ scope: 'local' }).then(function () {
            showForm('Sessão terminada.', 'ok');
        });
    });


    // ---- Apagar conta ----
    done.querySelector('.auth-done__delete').addEventListener('click', function () {
        if (!confirm(t('Apagar a conta? As tuas favoritas também são apagadas. Não dá para desfazer.'))) return;

        sb.functions.invoke('apagar-conta', { method: 'POST' }).then(function (r) {
            if (r.error) {
                // FunctionsFetchError = sem rede; o resto (resposta de erro do servidor) dá a mensagem geral
                alert(t(r.error.name === 'FunctionsFetchError'
                    ? 'Sem ligação. Verifica a internet e tenta outra vez.'
                    : 'Não foi possível. Tenta outra vez daqui a pouco.'));
                return;
            }
            return sb.auth.signOut({ scope: 'local' }).then(function () {
                showForm('Conta apagada.', 'ok');
            });
        }, function (err) {
            alert(t(errorText(err)));
        });
    });


    // ---- Arranque ----
    // Links como login.html?modo=criar&plano=premium (botões dos planos)
    var params = new URLSearchParams(location.search);
    var plan = params.get('plano');
    if (plan === 'premium' || plan === 'gratuito') {
        var radio = form.querySelector('input[name="plano"][value="' + plan + '"]');
        if (radio) radio.checked = true;
    }

    setMode(params.get('modo') === 'criar' ? 'criar' : 'login', false);
    if (sb) {
        sb.auth.getSession().then(function (r) {
            if (r.data.session) showDone();
        });
    }
})();

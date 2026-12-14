/* =========================================================
   BUSSTRACK - redefinir.js

   Página redefinir.html: escolher uma palavra-passe nova.
   Chega-se aqui pelo link do email "Esqueci-me da palavra-passe".
   O supabase-js lê o link (detectSessionInUrl) e dá uma sessão
   só para mudar a palavra-passe (evento PASSWORD_RECOVERY).

   Tem de ser carregado DEPOIS do idioma.js e do supabase.js.
   ========================================================= */

(function () {
    var t = window.BT_t || function (s) { return s; };
    var sb = window.btSupabase || null;
    var MIN_PASS = 8;

    var form = document.getElementById('reset-form');
    var status = document.querySelector('.auth-form__status');
    var goLogin = document.querySelector('.auth-done__go');
    var pass = document.getElementById('f-pass');
    var pass2 = document.getElementById('f-pass2');
    var submit = form.querySelector('.auth-form__submit');
    var ready = false;

    function showStatus(message, kind) {
        status.textContent = t(message);
        status.className = 'auth-form__status' + (kind ? ' is-' + kind : '');
    }

    function setError(input, message) {
        document.getElementById(input.id + '-erro').textContent = message ? t(message) : '';
        input.setAttribute('aria-invalid', message ? 'true' : 'false');
    }

    function showForm() {
        if (ready) return;
        ready = true;
        form.hidden = false;
        showStatus('', '');
        pass.focus();
    }

    function linkExpired() {
        form.hidden = true;
        showStatus('Este link já expirou ou já foi usado. No login, carrega outra vez em "Esqueci-me da palavra-passe".', 'error');
        goLogin.hidden = false;
    }

    // O link do email traz um erro quando expirou (ex.: #error_code=otp_expired)
    var hash = new URLSearchParams(location.hash.replace(/^#/, ''));
    if (!sb) {
        showStatus('Sem ligação. Verifica a internet e tenta outra vez.', 'error');
        return;
    }
    if (hash.get('error') || hash.get('error_code')) {
        linkExpired();
        return;
    }

    sb.auth.onAuthStateChange(function (event) {
        if (event === 'PASSWORD_RECOVERY') showForm();
    });

    // Se o evento já passou (a página carregou depressa), basta haver sessão
    sb.auth.getSession().then(function (r) {
        if (r.data.session) showForm();
        else setTimeout(function () { if (!ready) linkExpired(); }, 3000);
    });

    [pass, pass2].forEach(function (input) {
        input.addEventListener('input', function () { setError(input, ''); });
    });

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        setError(pass, '');
        setError(pass2, '');

        if (pass.value.length < MIN_PASS) {
            setError(pass, 'A palavra-passe precisa de pelo menos 8 caracteres.');
            pass.focus();
            return;
        }
        if (pass2.value !== pass.value) {
            setError(pass2, 'As duas palavras-passe não são iguais.');
            pass2.focus();
            return;
        }

        submit.disabled = true;
        sb.auth.updateUser({ password: pass.value }).then(function (r) {
            submit.disabled = false;
            if (r.error) {
                showStatus(r.error.code === 'same_password'
                    ? 'Essa já é a tua palavra-passe. Escolhe outra.'
                    : r.error.code === 'weak_password'
                        ? 'A palavra-passe precisa de pelo menos 8 caracteres.'
                        : 'Não foi possível. Tenta outra vez daqui a pouco.', 'error');
                return;
            }
            // Sai deste browser: entra-se outra vez com a palavra-passe nova
            sb.auth.signOut({ scope: 'local' }).then(function () {
                form.hidden = true;
                showStatus('Palavra-passe mudada. Já podes entrar com ela.', 'ok');
                goLogin.hidden = false;
                goLogin.focus();
            });
        }, function () {
            submit.disabled = false;
            showStatus('Sem ligação. Verifica a internet e tenta outra vez.', 'error');
        });
    });
})();

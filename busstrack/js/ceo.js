/* =========================================================
   BUSSTRACK - ceo.js

   Painel do CEO (ceo.html). Só abre a quem tem o cargo CEO.

   Segurança:
   - O site só tem a chave pública. Cada pedido é uma função
     ceo_* no servidor que volta a confirmar que a sessão é de
     um CEO (base-dados/migracoes/004_ceo.sql). Esconder a
     página não chegava: quem manda é o servidor.
   - Não há caixa de SQL: só as perguntas e ações fixas abaixo.
   - Os nomes das contas foram escritos por qualquer pessoa:
     entram na página só com textContent (nunca innerHTML).

   Tem de ser carregado DEPOIS do supabase.js (window.btSupabase).
   ========================================================= */

(function () {
    'use strict';

    var sb = window.btSupabase || null;
    var POR_PAGINA = 25;
    var MAX_CSV = 1000;
    var SEPARADORES = ['resumo', 'contas', 'linhas', 'atividade'];

    var estado = {
        eu: null,               // id da conta com sessão
        separador: 'resumo',
        carregado: {},          // separadores já carregados
        dias: 30,
        registos: null,         // últimos dados do gráfico (para redesenhar)
        contas: { inicio: 0, pesquisa: '', plano: '', cargo: '', total: 0, linhas: [] },
        bloqueado: false
    };

    function $(id) { return document.getElementById(id); }


    /* -----------------------------------------------------
       Pequenas ajudas
       ----------------------------------------------------- */

    // Cria um elemento com texto (sempre textContent)
    function el(tag, classe, texto) {
        var e = document.createElement(tag);
        if (classe) e.className = classe;
        if (texto !== undefined && texto !== null) e.textContent = String(texto);
        return e;
    }

    function svg(tag, atributos) {
        var e = document.createElementNS('http://www.w3.org/2000/svg', tag);
        Object.keys(atributos || {}).forEach(function (k) { e.setAttribute(k, atributos[k]); });
        return e;
    }

    function limpar(e) { while (e.firstChild) e.removeChild(e.firstChild); }

    function numero(n) { return Number(n || 0).toLocaleString('pt-PT'); }

    function dois(n) { return ('0' + n).slice(-2); }

    function data(valor) {
        if (!valor) return '';
        var d = new Date(valor);
        return dois(d.getDate()) + '/' + dois(d.getMonth() + 1) + '/' + d.getFullYear();
    }

    function dataHora(valor) {
        if (!valor) return '';
        var d = new Date(valor);
        return data(valor) + ' ' + dois(d.getHours()) + ':' + dois(d.getMinutes());
    }

    // "2026-12-15" (dia do servidor, hora de Lisboa) sem mexer no fuso
    function dia(texto) {
        var p = String(texto).split('-');
        return { ano: +p[0], mes: +p[1], dia: +p[2], curto: p[2] + '/' + p[1] };
    }

    function primeiroNome(nome) { return String(nome || '').trim().split(/\s+/)[0] || ''; }

    function plural(n, um, varios) { return numero(n) + ' ' + (Number(n) === 1 ? um : varios); }

    // Cores das linhas vêm da base de dados: só aceitamos #rgb / #rrggbb
    function corSegura(cor) { return /^#[0-9a-f]{3}([0-9a-f]{3})?$/i.test(String(cor || '')) ? cor : ''; }

    function numeroDaLinha(numeroLinha, cor) {
        var s = el('span', 'ceo-line-num', numeroLinha);
        if (corSegura(cor)) s.style.setProperty('--cor', cor);
        return s;
    }


    /* -----------------------------------------------------
       Servidor: rpc() com os erros já em português
       ----------------------------------------------------- */

    var ERROS = {
        sem_permissao: 'Sem permissão. Esta página é só para a administração.',
        sessao: 'A sessão terminou. Entra outra vez.',
        nao_pode_a_si_proprio: 'Não podes fazer isto à tua própria conta.',
        ultimo_ceo: 'Tem de ficar pelo menos um CEO.',
        conta_com_cargo: 'Tira primeiro o cargo a esta conta.',
        conta_nao_encontrada: 'Esta conta já não existe.',
        plano_invalido: 'Esse plano não existe.',
        cargo_invalido: 'O cargo pode ter no máximo 60 letras.',
        ligacao: 'Sem ligação. Verifica a internet e tenta outra vez.',
        outro: 'Não foi possível. Tenta outra vez daqui a pouco.'
    };

    function codigoDoErro(err) {
        var msg = String((err && err.message) || '');
        if (!navigator.onLine || (err && err.name === 'TypeError') || /Failed to fetch|NetworkError/i.test(msg)) return 'ligacao';
        if ((err && err.code === 'PGRST301') || /JWT/i.test(msg)) return 'sessao';
        if (err && err.code === '42501') return 'sem_permissao';
        var conhecidos = ['sem_permissao', 'nao_pode_a_si_proprio', 'ultimo_ceo', 'conta_com_cargo',
            'conta_nao_encontrada', 'plano_invalido', 'cargo_invalido'];
        for (var i = 0; i < conhecidos.length; i++) {
            if (msg.indexOf(conhecidos[i]) !== -1) return conhecidos[i];
        }
        return 'outro';
    }

    function rpc(nome, args) {
        return sb.rpc(nome, args || {}).then(function (r) {
            if (r.error) {
                var codigo = codigoDoErro(r.error);
                var e = new Error(ERROS[codigo]);
                e.codigo = codigo;
                throw e;
            }
            return r.data;
        }, function (err) {
            var e = new Error(ERROS.ligacao);
            e.codigo = codigoDoErro(err) === 'outro' ? 'ligacao' : codigoDoErro(err);
            throw e;
        });
    }

    // O título já diz "só para a administração": a frase explica o que aconteceu
    function textoSemAcesso(e) {
        return e.codigo === 'sessao' ? ERROS.sessao : 'A tua conta já não tem acesso ao painel do CEO.';
    }

    // Erro a meio: sem permissão / sessão terminada fecha o painel; o resto é um aviso
    function falhou(e) {
        if (e && (e.codigo === 'sem_permissao' || e.codigo === 'sessao')) semAcesso(textoSemAcesso(e));
        else aviso((e && e.message) || ERROS.outro, true);
    }


    /* -----------------------------------------------------
       Estados da página
       ----------------------------------------------------- */

    var painel = $('ceo-painel');

    function semAcesso(texto) {
        estado.bloqueado = true;
        fecharMenu();
        var dlg = $('ceo-dialogo');
        if (dlg.open) dlg.close();
        $('ceo-a-verificar').hidden = true;
        painel.hidden = true;
        $('ceo-sem-acesso-texto').textContent = texto || 'A tua conta não tem acesso ao painel do CEO.';
        $('ceo-sem-acesso').hidden = false;
    }

    var avisoTimer = null;
    function aviso(texto, erro) {
        var t = $('ceo-aviso');
        clearTimeout(avisoTimer);
        t.hidden = true;
        t.textContent = texto;
        t.classList.toggle('is-error', !!erro);
        // Volta a mostrar no próximo quadro (assim a entrada curta repete). O tempo só conta
        // a partir daí: com o separador em segundo plano o quadro pode demorar.
        requestAnimationFrame(function () {
            t.hidden = false;
            clearTimeout(avisoTimer);
            avisoTimer = setTimeout(function () { t.hidden = true; }, erro ? 6000 : 3500);
        });
    }

    function aCarregar(sim) { painel.classList.toggle('is-loading', !!sim); }


    /* -----------------------------------------------------
       Separadores (o #hash escolhe: #resumo, #contas, ...)
       ----------------------------------------------------- */

    var abas = Array.prototype.slice.call(document.querySelectorAll('.ceo-tabs__tab'));

    function separadorDoHash() {
        var h = location.hash.replace('#', '');
        return SEPARADORES.indexOf(h) !== -1 ? h : 'resumo';
    }

    function escolher(nome, focar) {
        estado.separador = nome;
        abas.forEach(function (a) {
            var sim = a.getAttribute('data-tab') === nome;
            a.setAttribute('aria-selected', sim ? 'true' : 'false');
            a.tabIndex = sim ? 0 : -1;
            if (sim && focar) a.focus();
            $('painel-' + a.getAttribute('data-tab')).hidden = !sim;
        });
        // O gráfico mede a largura da caixa: escondido mede 0, por isso redesenha ao voltar
        if (nome === 'resumo' && estado.registos) desenharRegistos();
        carregar(nome, false);
    }

    abas.forEach(function (a, i) {
        a.addEventListener('click', function () {
            var nome = a.getAttribute('data-tab');
            if (history.replaceState) history.replaceState(null, '', '#' + nome);
            escolher(nome, false);
        });
        // Setas esquerda/direita mudam de separador
        a.addEventListener('keydown', function (e) {
            var d = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
            if (!d) return;
            e.preventDefault();
            var proximo = abas[(i + d + abas.length) % abas.length];
            proximo.click();
            proximo.focus();
        });
    });

    window.addEventListener('hashchange', function () {
        if (!painel.hidden) escolher(separadorDoHash(), false);
    });

    function carregar(nome, forcar) {
        if (estado.bloqueado) return;
        if (estado.carregado[nome] && !forcar) return;
        var f = { resumo: carregarResumo, contas: carregarContas, linhas: carregarLinhas, atividade: carregarAtividade }[nome];
        aCarregar(true);
        f().then(function () {
            estado.carregado[nome] = true;
        }).catch(falhou).then(function () { aCarregar(false); });
    }

    $('ceo-atualizar').addEventListener('click', function () {
        estado.carregado = {};
        carregar(estado.separador, true);
    });


    /* -----------------------------------------------------
       RESUMO
       ----------------------------------------------------- */

    function carregarResumo() {
        return Promise.all([
            rpc('ceo_resumo'),
            rpc('ceo_registos_por_dia', { p_dias: estado.dias }),
            rpc('ceo_linhas_favoritas')
        ]).then(function (r) {
            desenharNumeros(r[0] || {});
            desenharPlanos(r[0] || {});
            estado.registos = r[1] || [];
            desenharRegistos();
            desenharFavoritas(r[2] || []);
        });
    }

    function desenharNumeros(r) {
        var caixa = $('resumo-numeros');
        limpar(caixa);
        var cartoes = [
            ['Contas', numero(r.contas), '+' + numero(r.novas_7d) + ' nos últimos 7 dias'],
            ['Novas em 30 dias', numero(r.novas_30d), 'contas criadas'],
            ['Ativas em 7 dias', numero(r.ativas_7d), 'entraram na última semana'],
            ['Premium pago', numero(r.premium_pago), '+' + numero(r.em_experiencia) + ' em experiência'],
            ['Com favoritas', numero(r.contas_com_favoritas), plural(r.favoritas, 'favorita', 'favoritas') + ' no total'],
            ['Administração', plural(r.ceos, 'CEO', 'CEOs'), plural(r.administradores, 'administrador', 'administradores')],
            ['Rede', plural(r.linhas, 'linha', 'linhas'), numero(r.paragens) + ' paragens · ' + numero(r.viagens_ativas) + ' viagens'],
            ['Horários', r.versao_horarios ? 'Versão ' + r.versao_horarios : '—',
                r.horarios_atualizados_em ? 'atualizados em ' + data(r.horarios_atualizados_em) : 'sem data']
        ];
        cartoes.forEach(function (c) {
            var t = el('div', 'ceo-tile');
            t.appendChild(el('p', 'ceo-tile__label', c[0]));
            t.appendChild(el('p', 'ceo-tile__value', c[1]));
            t.appendChild(el('p', 'ceo-tile__sub', c[2]));
            caixa.appendChild(t);
        });
    }

    // Planos: uma barra dividida em três partes, com legenda
    function desenharPlanos(r) {
        var caixa = $('planos-grafico');
        limpar(caixa);
        var partes = [
            { nome: 'Premium pago', valor: Number(r.premium_pago || 0), classe: 'is-s1' },
            { nome: 'Em experiência', valor: Number(r.em_experiencia || 0), classe: 'is-s2' },
            { nome: 'Gratuito', valor: Number(r.gratuitas || 0), classe: 'is-s3' }
        ];
        var total = partes.reduce(function (s, p) { return s + p.valor; }, 0);
        if (!total) { caixa.appendChild(el('p', 'ceo-empty', 'Ainda não há contas.')); return; }

        var barra = el('div', 'ceo-plans__bar');
        barra.setAttribute('role', 'list');
        barra.setAttribute('aria-label', 'Planos das contas');
        var legenda = el('ul', 'ceo-legend');
        partes.forEach(function (p) {
            var pct = Math.round(p.valor / total * 100);
            if (p.valor > 0) {
                var bloco = el('div', 'ceo-plans__part ' + p.classe, pct + '%');
                bloco.style.flex = p.valor + ' 1 0';
                bloco.setAttribute('role', 'listitem');
                bloco.tabIndex = 0;
                bloco.title = p.nome + ': ' + plural(p.valor, 'conta', 'contas') + ' (' + pct + '%)';
                bloco.setAttribute('aria-label', bloco.title);
                barra.appendChild(bloco);
            }
            var li = el('li');
            li.appendChild(el('span', 'ceo-legend__key ' + p.classe));
            li.appendChild(el('span', 'ceo-legend__name', p.nome));
            li.appendChild(el('span', 'ceo-legend__value', numero(p.valor)));
            legenda.appendChild(li);
        });
        caixa.appendChild(barra);
        caixa.appendChild(legenda);

        // A percentagem só fica dentro do bloco se couber (nunca cortada)
        Array.prototype.forEach.call(barra.children, function (b) {
            if (b.scrollWidth > b.clientWidth + 1) b.textContent = '';
        });
    }

    // Escala do eixo: 0 e números redondos até passar o máximo
    function marcas(max) {
        if (max <= 0) return [0, 1];
        var bruto = max / 4;
        var ordem = Math.pow(10, Math.floor(Math.log(bruto) / Math.LN10));
        var passo = [1, 2, 5, 10].map(function (m) { return m * ordem; }).filter(function (v) { return v >= bruto; })[0];
        passo = Math.max(1, Math.round(passo));
        var topo = Math.ceil(max / passo) * passo;
        var lista = [];
        for (var v = 0; v <= topo; v += passo) lista.push(v);
        return lista;
    }

    var DIAS_SEMANA = ['Domingo', 'Segunda', 'Terça', 'Quarta', 'Quinta', 'Sexta', 'Sábado'];

    // Contas novas por dia: colunas finas, uma cor, tooltip ao passar e com as setas
    function desenharRegistos() {
        var linhas = estado.registos || [];
        var caixa = $('registos-grafico');
        limpar(caixa);

        var soma = linhas.reduce(function (s, l) { return s + (l.novas || 0); }, 0);
        $('registos-sub').textContent = plural(soma, 'conta nova', 'contas novas') + ' nos últimos ' + linhas.length + ' dias';

        // Tabela (para quem não vê o gráfico ou quer os números todos)
        var tabela = $('registos-tabela');
        limpar(tabela);
        var cab = el('tr');
        cab.appendChild(el('th', null, 'Dia'));
        cab.appendChild(el('th', 'is-num', 'Contas novas'));
        var thead = el('thead'); thead.appendChild(cab); tabela.appendChild(thead);
        var tbody = el('tbody');
        linhas.slice().reverse().forEach(function (l) {
            var d = dia(l.dia);
            var tr = el('tr');
            tr.appendChild(el('td', null, d.curto + '/' + d.ano));
            tr.appendChild(el('td', 'is-num', numero(l.novas)));
            tbody.appendChild(tr);
        });
        tabela.appendChild(tbody);

        if (!linhas.length) return;

        var W = Math.max(280, caixa.clientWidth);
        var H = 220;
        var m = { esq: 36, dir: 8, cima: 14, baixo: 26 };
        var pw = W - m.esq - m.dir;
        var ph = H - m.cima - m.baixo;
        var max = Math.max.apply(null, linhas.map(function (l) { return l.novas || 0; }));
        var ticks = marcas(max);
        var topo = ticks[ticks.length - 1];
        var faixa = pw / linhas.length;
        var largura = Math.max(1, Math.min(24, faixa - 2));   // 2px de espaço entre colunas

        var s = svg('svg', { viewBox: '0 0 ' + W + ' ' + H, role: 'img', tabindex: '0',
            'aria-label': 'Contas novas por dia, últimos ' + linhas.length + ' dias. Máximo de ' + numero(max) + ' num dia. Usa as setas para ver cada dia.' });

        ticks.forEach(function (v) {
            var y = m.cima + ph - (v / topo) * ph;
            s.appendChild(svg('line', { x1: m.esq, x2: W - m.dir, y1: y, y2: y, 'class': v === 0 ? 'ceo-base-line' : 'ceo-grid-line' }));
            var t = svg('text', { x: m.esq - 8, y: y + 4, 'text-anchor': 'end', 'class': 'ceo-tick' });
            t.textContent = numero(v);
            s.appendChild(t);
        });

        var colunas = linhas.map(function (l, i) {
            var h = ((l.novas || 0) / topo) * ph;
            var x = m.esq + i * faixa + (faixa - largura) / 2;
            var y = m.cima + ph - h;
            var p = svg('path', { 'class': 'ceo-col' });
            if (h > 0) {
                var r = Math.min(4, largura / 2, h);
                p.setAttribute('d', 'M' + x + ',' + (y + h) + 'V' + (y + r) + 'Q' + x + ',' + y + ' ' + (x + r) + ',' + y +
                    'H' + (x + largura - r) + 'Q' + (x + largura) + ',' + y + ' ' + (x + largura) + ',' + (y + r) + 'V' + (y + h) + 'Z');
            }
            s.appendChild(p);
            return { el: p, cx: x + largura / 2, y: y };
        });

        // Eixo de baixo: primeiro dia e hoje
        var primeiro = svg('text', { x: m.esq, y: H - 6, 'text-anchor': 'start', 'class': 'ceo-tick' });
        primeiro.textContent = dia(linhas[0].dia).curto;
        var hoje = svg('text', { x: W - m.dir, y: H - 6, 'text-anchor': 'end', 'class': 'ceo-tick' });
        hoje.textContent = 'Hoje';
        s.appendChild(primeiro);
        s.appendChild(hoje);
        caixa.appendChild(s);

        var dica = el('div', 'ceo-tip');
        dica.hidden = true;
        caixa.appendChild(dica);

        var atual = -1;
        function mostrar(i) {
            if (atual >= 0) colunas[atual].el.classList.remove('is-hot');
            atual = i;
            if (i < 0) { dica.hidden = true; return; }
            var l = linhas[i];
            var d = dia(l.dia);
            var semana = DIAS_SEMANA[new Date(d.ano, d.mes - 1, d.dia).getDay()];
            colunas[i].el.classList.add('is-hot');
            limpar(dica);
            dica.appendChild(el('b', null, plural(l.novas, 'conta', 'contas')));
            dica.appendChild(document.createTextNode(semana + ', ' + d.curto + (i === linhas.length - 1 ? ' (hoje)' : '')));
            var escala = caixa.clientWidth / W;
            var esquerda = Math.min(Math.max(colunas[i].cx * escala, 60), caixa.clientWidth - 60);
            dica.style.left = esquerda + 'px';
            dica.style.top = (Math.min(colunas[i].y, m.cima + ph) * escala) + 'px';
            dica.hidden = false;
        }

        // O ponteiro escolhe a coluna mais perto (não é preciso acertar na coluna fina)
        s.addEventListener('pointermove', function (e) {
            var caixaR = s.getBoundingClientRect();
            var x = (e.clientX - caixaR.left) * (W / caixaR.width) - m.esq;
            mostrar(Math.max(0, Math.min(linhas.length - 1, Math.floor(x / faixa))));
        });
        s.addEventListener('pointerleave', function () { if (document.activeElement !== s) mostrar(-1); });
        s.addEventListener('focus', function () { mostrar(atual >= 0 ? atual : linhas.length - 1); });
        s.addEventListener('blur', function () { mostrar(-1); });
        s.addEventListener('keydown', function (e) {
            var d = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
            if (e.key === 'Home') { e.preventDefault(); mostrar(0); return; }
            if (e.key === 'End') { e.preventDefault(); mostrar(linhas.length - 1); return; }
            if (!d) return;
            e.preventDefault();
            mostrar(Math.max(0, Math.min(linhas.length - 1, (atual < 0 ? linhas.length - 1 : atual) + d)));
        });
    }

    // 7 / 30 / 90 dias
    Array.prototype.forEach.call(document.querySelectorAll('.ceo-seg__btn'), function (b, _, todos) {
        b.addEventListener('click', function () {
            Array.prototype.forEach.call(todos, function (o) { o.setAttribute('aria-pressed', o === b ? 'true' : 'false'); });
            estado.dias = Number(b.getAttribute('data-dias'));
            aCarregar(true);
            rpc('ceo_registos_por_dia', { p_dias: estado.dias }).then(function (r) {
                estado.registos = r || [];
                desenharRegistos();
            }).catch(falhou).then(function () { aCarregar(false); });
        });
    });

    // Redesenha o gráfico quando a janela muda de largura
    var redesenhoTimer = null;
    window.addEventListener('resize', function () {
        clearTimeout(redesenhoTimer);
        redesenhoTimer = setTimeout(function () {
            if (estado.registos && !painel.hidden && !$('painel-resumo').hidden) desenharRegistos();
        }, 150);
    });

    function desenharFavoritas(linhas) {
        var lista = $('favoritas-lista');
        limpar(lista);
        var top = linhas.filter(function (l) { return l.contas > 0; }).slice(0, 5);
        if (!top.length) { lista.appendChild(el('li', 'ceo-empty', 'Ainda ninguém guardou linhas nas favoritas.')); return; }
        var max = top[0].contas;
        top.forEach(function (l) {
            var li = el('li');
            li.appendChild(numeroDaLinha(l.numero, l.cor));
            var meio = el('div');
            meio.appendChild(el('span', 'ceo-bars__name', l.nome));
            var pista = el('span', 'ceo-bars__track');
            var barra = el('span', 'ceo-bars__fill');
            barra.style.width = Math.max(2, l.contas / max * 100) + '%';
            if (corSegura(l.cor)) barra.style.setProperty('--cor', l.cor);
            pista.appendChild(barra);
            meio.appendChild(pista);
            li.appendChild(meio);
            li.appendChild(el('span', 'ceo-bars__value', numero(l.contas)));
            li.setAttribute('aria-label', 'Linha ' + l.numero + ', ' + l.nome + ': ' + plural(l.contas, 'conta', 'contas'));
            lista.appendChild(li);
        });
    }


    /* -----------------------------------------------------
       CONTAS
       ----------------------------------------------------- */

    var c = estado.contas;

    function argsContas(limite, inicio) {
        return {
            p_pesquisa: c.pesquisa,
            p_plano: c.plano || null,
            p_cargo: c.cargo || null,
            p_limite: limite,
            p_inicio: inicio
        };
    }

    function carregarContas() {
        return rpc('ceo_contas', argsContas(POR_PAGINA, c.inicio)).then(function (linhas) {
            linhas = linhas || [];
            // A página ficou vazia (ex.: apagou-se a última conta dela): volta uma atrás
            if (!linhas.length && c.inicio > 0) {
                c.inicio = Math.max(0, c.inicio - POR_PAGINA);
                return carregarContas();
            }
            c.linhas = linhas;
            c.total = linhas.length ? Number(linhas[0].total) : 0;
            desenharContas();
        });
    }

    function planoDaConta(conta) {
        var s = el('span');
        if (conta.plano === 'premium') {
            s.appendChild(el('span', 'ceo-plan is-premium', 'Premium'));
        } else if (conta.plano_efetivo === 'premium') {
            s.appendChild(el('span', 'ceo-plan is-trial', 'Experiência'));
            s.appendChild(el('span', 'ceo-plan__until', 'até ' + data(conta.experiencia_ate)));
        } else {
            s.appendChild(el('span', 'ceo-plan', 'Gratuito'));
        }
        return s;
    }

    function nomePlano(conta) {
        if (conta.plano === 'premium') return 'Premium';
        if (conta.plano_efetivo === 'premium') return 'Experiência';
        return 'Gratuito';
    }

    function desenharContas() {
        var corpo = $('contas-corpo');
        limpar(corpo);

        if (!c.linhas.length) {
            var tr0 = el('tr');
            var td0 = el('td', 'ceo-empty', c.pesquisa || c.plano || c.cargo ? 'Nenhuma conta com estes filtros.' : 'Ainda não há contas.');
            td0.colSpan = 6;
            tr0.appendChild(td0);
            corpo.appendChild(tr0);
        }

        c.linhas.forEach(function (conta) {
            var tr = el('tr');

            var tdConta = el('td', 'ceo-account');
            var linhaNome = el('div', 'ceo-account__name');
            linhaNome.appendChild(el('span', null, conta.nome));
            if (conta.cargo) {
                var selo = el('span', 'role-badge');
                selo.appendChild(el('span', null, conta.cargo));
                linhaNome.appendChild(selo);
            }
            if (conta.id === estado.eu) linhaNome.appendChild(el('span', 'ceo-account__you', '(tu)'));
            tdConta.appendChild(linhaNome);
            tdConta.appendChild(el('div', 'ceo-account__email', conta.email));
            tr.appendChild(tdConta);

            var tdPlano = el('td');
            tdPlano.setAttribute('data-label', 'Plano');
            tdPlano.appendChild(planoDaConta(conta));
            tr.appendChild(tdPlano);

            var tdCriada = el('td', null, data(conta.criado_em));
            tdCriada.setAttribute('data-label', 'Criada em');
            tr.appendChild(tdCriada);

            var tdAcesso = el('td', conta.ultimo_acesso ? null : 'is-muted', conta.ultimo_acesso ? dataHora(conta.ultimo_acesso) : 'nunca');
            tdAcesso.setAttribute('data-label', 'Último acesso');
            tr.appendChild(tdAcesso);

            var tdFav = el('td', 'is-num', numero(conta.favoritas));
            tdFav.setAttribute('data-label', 'Favoritas');
            tr.appendChild(tdFav);

            var tdAcoes = el('td', 'ceo-actions');
            var btn = el('button', 'ceo-row-btn');
            btn.type = 'button';
            btn.setAttribute('aria-haspopup', 'menu');
            btn.setAttribute('aria-expanded', 'false');
            btn.setAttribute('aria-label', 'Ações para ' + conta.nome);
            btn.appendChild(svgIcone('i-dots'));
            btn.addEventListener('click', function () { abrirMenu(btn, conta); });
            tdAcoes.appendChild(btn);
            tr.appendChild(tdAcoes);

            corpo.appendChild(tr);
        });

        var info = $('contas-info');
        if (!c.total) info.textContent = '';
        else info.textContent = numero(c.inicio + 1) + '–' + numero(c.inicio + c.linhas.length) + ' de ' + numero(c.total);
        $('contas-anterior').disabled = c.inicio <= 0;
        $('contas-seguinte').disabled = c.inicio + c.linhas.length >= c.total;
    }

    function svgIcone(id) {
        var s = svg('svg', { 'class': 'icon', 'aria-hidden': 'true' });
        s.appendChild(svg('use', { href: '#' + id }));
        return s;
    }

    function recarregarContas() {
        aCarregar(true);
        return carregarContas().catch(falhou).then(function () { aCarregar(false); });
    }

    // Pesquisa (espera 300 ms depois da última tecla) e filtros
    var pesquisaTimer = null;
    $('contas-pesquisa').addEventListener('input', function (e) {
        clearTimeout(pesquisaTimer);
        pesquisaTimer = setTimeout(function () {
            c.pesquisa = e.target.value.trim();
            c.inicio = 0;
            recarregarContas();
        }, 300);
    });
    $('contas-plano').addEventListener('change', function (e) { c.plano = e.target.value; c.inicio = 0; recarregarContas(); });
    $('contas-cargo').addEventListener('change', function (e) { c.cargo = e.target.value; c.inicio = 0; recarregarContas(); });
    $('contas-anterior').addEventListener('click', function () { c.inicio = Math.max(0, c.inicio - POR_PAGINA); recarregarContas(); });
    $('contas-seguinte').addEventListener('click', function () { c.inicio += POR_PAGINA; recarregarContas(); });


    /* ---- Menu das ações de uma conta ---- */

    var menu = $('ceo-menu');
    var menuBotao = null;

    function fecharMenu(devolverFoco) {
        if (menu.hidden) return;
        menu.hidden = true;
        if (menuBotao) {
            menuBotao.setAttribute('aria-expanded', 'false');
            if (devolverFoco) menuBotao.focus();
        }
        menuBotao = null;
    }

    function abrirMenu(botao, conta) {
        var mesmo = menuBotao === botao;
        fecharMenu();
        if (mesmo) return;

        limpar(menu);
        var itens = [];
        if (conta.cargo !== 'CEO') itens.push(['Tornar CEO', function () { acaoTornarCeo(conta); }]);
        itens.push(['Dar outro cargo…', function () { acaoOutroCargo(conta); }]);
        if (conta.cargo) itens.push(['Tirar cargo', function () { acaoTirarCargo(conta); }]);
        if (conta.plano === 'premium') itens.push(['Tirar Premium', function () { acaoPlano(conta, 'gratuito'); }]);
        else itens.push(['Dar Premium', function () { acaoPlano(conta, 'premium'); }]);
        itens.push(null);
        itens.push(['Apagar conta', function () { acaoApagar(conta); }, true]);

        itens.forEach(function (it) {
            if (!it) { menu.appendChild(el('div', 'ceo-menu__sep')); return; }
            var b = el('button', 'ceo-menu__item' + (it[2] ? ' is-danger' : ''), it[0]);
            b.type = 'button';
            b.setAttribute('role', 'menuitem');
            b.tabIndex = -1;
            b.addEventListener('click', function () { fecharMenu(false); it[1](); });
            menu.appendChild(b);
        });

        menuBotao = botao;
        botao.setAttribute('aria-expanded', 'true');
        menu.hidden = false;
        var r = botao.getBoundingClientRect();
        var largura = menu.offsetWidth;
        var altura = menu.offsetHeight;
        var esquerda = Math.max(8, Math.min(r.right - largura, document.documentElement.clientWidth - largura - 8));
        var cima = r.bottom + 4;
        if (cima + altura > window.innerHeight - 8) cima = Math.max(8, r.top - altura - 4);
        menu.style.left = (esquerda + window.scrollX) + 'px';
        menu.style.top = (cima + window.scrollY) + 'px';
        menu.querySelector('.ceo-menu__item').focus();
    }

    menu.addEventListener('keydown', function (e) {
        var itens = Array.prototype.slice.call(menu.querySelectorAll('.ceo-menu__item'));
        var i = itens.indexOf(document.activeElement);
        if (e.key === 'Escape') { e.preventDefault(); fecharMenu(true); }
        else if (e.key === 'ArrowDown') { e.preventDefault(); itens[(i + 1) % itens.length].focus(); }
        else if (e.key === 'ArrowUp') { e.preventDefault(); itens[(i - 1 + itens.length) % itens.length].focus(); }
        else if (e.key === 'Tab') fecharMenu(false);
    });

    document.addEventListener('click', function (e) {
        if (!menu.hidden && !menu.contains(e.target) && !(menuBotao && menuBotao.contains(e.target))) fecharMenu(false);
    });
    window.addEventListener('resize', function () { fecharMenu(false); });


    /* ---- Janela de confirmação (um <dialog>, nunca confirm()) ---- */

    var dlg = $('ceo-dialogo');
    var dlgOk = $('ceo-dialogo-ok');
    var dlgErro = $('ceo-dialogo-erro');
    var dlgAtual = null;

    // texto: lista de pedaços; { b: '...' } fica a negrito (sempre como texto)
    function confirmar(op) {
        dlgAtual = op;
        $('ceo-dialogo-titulo').textContent = op.titulo;
        var p = $('ceo-dialogo-texto');
        limpar(p);
        op.texto.forEach(function (t) {
            p.appendChild(typeof t === 'string' ? document.createTextNode(t) : el('b', null, t.b));
        });
        var extra = $('ceo-dialogo-extra');
        limpar(extra);
        if (op.extra) op.extra(extra);
        dlgErro.textContent = '';
        dlgOk.textContent = op.ok;
        dlgOk.className = 'ceo-btn ' + (op.perigo ? 'ceo-btn--danger' : 'ceo-btn--primary');
        dlgOk.disabled = !!op.validar && !op.validar();
        dlg.showModal();
        var primeiro = extra.querySelector('input');
        if (primeiro) primeiro.focus();
    }

    function revalidar() { if (dlgAtual && dlgAtual.validar) dlgOk.disabled = !dlgAtual.validar(); }

    dlg.addEventListener('input', revalidar);
    dlg.addEventListener('change', revalidar);

    dlg.querySelector('form').addEventListener('submit', function (e) {
        var botao = e.submitter;
        if (!botao || botao.value !== 'ok') return;          // Cancelar: deixa fechar
        e.preventDefault();
        if (!dlgAtual || dlgOk.disabled) return;
        var op = dlgAtual;
        dlgOk.disabled = true;
        dlgErro.textContent = '';
        op.acao().then(function () {
            dlg.close();
            aviso(op.feito);
            depoisDeMudar();
        }).catch(function (err) {
            if (err && (err.codigo === 'sem_permissao' || err.codigo === 'sessao')) { semAcesso(textoSemAcesso(err)); return; }
            dlgErro.textContent = (err && err.message) || ERROS.outro;
            dlgOk.disabled = false;
        });
    });

    dlg.addEventListener('close', function () { dlgAtual = null; });

    // Depois de uma ação: a lista desta página e os outros separadores ficam por atualizar
    function depoisDeMudar() {
        estado.carregado.resumo = false;
        estado.carregado.atividade = false;
        recarregarContas();
    }

    function campo(rotulo, atributos) {
        var l = el('label');
        l.appendChild(el('span', null, rotulo));
        var i = el('input', 'ceo-input');
        Object.keys(atributos).forEach(function (k) { i.setAttribute(k, atributos[k]); });
        l.appendChild(i);
        return { label: l, input: i };
    }

    function acaoTornarCeo(conta) {
        confirmar({
            titulo: 'Tornar CEO',
            texto: [{ b: conta.nome }, ' passa a ser CEO: vê este painel e entra nos administradores (gere horários, autocarros e condutores).'],
            ok: 'Tornar CEO',
            feito: conta.nome + ' é agora CEO.',
            acao: function () { return rpc('ceo_definir_cargo', { p_conta: conta.id, p_cargo: 'CEO', p_admin: true }); }
        });
    }

    function acaoOutroCargo(conta) {
        var cargo, admin;
        confirmar({
            titulo: 'Dar outro cargo',
            texto: ['Escolhe o cargo de ', { b: conta.nome }, ' na PrimeTech Corporate.'],
            ok: 'Guardar cargo',
            extra: function (caixa) {
                cargo = campo('Cargo', { type: 'text', maxlength: '60', autocomplete: 'off', placeholder: 'Ex.: Diretora de Operações' });
                if (conta.cargo && conta.cargo !== 'CEO') cargo.input.value = conta.cargo;
                caixa.appendChild(cargo.label);
                var l = el('label', 'ceo-check');
                admin = el('input');
                admin.type = 'checkbox';
                admin.checked = !!conta.administrador;
                l.appendChild(admin);
                l.appendChild(el('span', null, 'Com administração (gere horários, autocarros e condutores)'));
                caixa.appendChild(l);
            },
            validar: function () { return cargo.input.value.trim().length > 0; },
            get feito() { return conta.nome + ' tem agora o cargo ' + cargo.input.value.trim() + '.'; },
            acao: function () {
                return rpc('ceo_definir_cargo', { p_conta: conta.id, p_cargo: cargo.input.value.trim(), p_admin: admin.checked });
            }
        });
    }

    function acaoTirarCargo(conta) {
        confirmar({
            titulo: 'Tirar cargo',
            texto: [{ b: conta.nome }, ' deixa de ser ', { b: conta.cargo }, ' e sai dos administradores.'],
            ok: 'Tirar cargo',
            perigo: true,
            feito: conta.nome + ' já não tem cargo.',
            acao: function () { return rpc('ceo_definir_cargo', { p_conta: conta.id, p_cargo: null, p_admin: false }); }
        });
    }

    function acaoPlano(conta, plano) {
        var dar = plano === 'premium';
        confirmar({
            titulo: dar ? 'Dar Premium' : 'Tirar Premium',
            texto: dar
                ? ['A conta de ', { b: conta.nome }, ' passa a ter o Premium sem pagar.']
                : ['A conta de ', { b: conta.nome }, ' volta ao plano Gratuito', conta.plano_efetivo === 'premium' && conta.experiencia_ate ? ' (a experiência grátis continua até ao fim).' : '.'],
            ok: dar ? 'Dar Premium' : 'Tirar Premium',
            perigo: !dar,
            feito: dar ? conta.nome + ' tem agora o Premium.' : conta.nome + ' voltou ao plano Gratuito.',
            acao: function () { return rpc('ceo_definir_plano', { p_conta: conta.id, p_plano: plano }); }
        });
    }

    function acaoApagar(conta) {
        var confirma;
        confirmar({
            titulo: 'Apagar conta',
            texto: ['Vais apagar a conta de ', { b: conta.nome }, ' (', { b: conta.email }, ') e as favoritas dela. Não dá para desfazer.'],
            ok: 'Apagar conta',
            perigo: true,
            extra: function (caixa) {
                confirma = campo('Para confirmar, escreve o nome da conta', { type: 'text', autocomplete: 'off', spellcheck: 'false' });
                caixa.appendChild(confirma.label);
            },
            validar: function () { return confirma.input.value.trim() === String(conta.nome).trim(); },
            feito: 'A conta de ' + conta.nome + ' foi apagada.',
            acao: function () { return rpc('ceo_apagar_conta', { p_conta: conta.id }); }
        });
    }


    /* ---- Exportar CSV (gerado no browser, com os filtros atuais) ---- */

    function celula(v) {
        var s = v === null || v === undefined ? '' : String(v);
        if (/^[=+\-@\t\r]/.test(s)) s = "'" + s;           // o Excel não executa fórmulas
        return '"' + s.replace(/"/g, '""') + '"';
    }

    $('contas-csv').addEventListener('click', function () {
        var botao = this;
        botao.disabled = true;
        rpc('ceo_contas', argsContas(MAX_CSV, 0)).then(function (linhas) {
            linhas = linhas || [];
            var cab = ['Nome', 'Email', 'Plano', 'Experiência até', 'Cargo', 'Administração', 'Criada em', 'Último acesso', 'Favoritas'];
            var texto = [cab.map(celula).join(';')].concat(linhas.map(function (l) {
                return [l.nome, l.email, nomePlano(l), l.plano !== 'premium' && l.plano_efetivo === 'premium' ? data(l.experiencia_ate) : '',
                    l.cargo || '', l.administrador ? 'Sim' : 'Não', data(l.criado_em), l.ultimo_acesso ? dataHora(l.ultimo_acesso) : 'nunca',
                    l.favoritas].map(celula).join(';');
            })).join('\r\n');
            var blob = new Blob(['﻿' + texto], { type: 'text/csv;charset=utf-8' });
            var url = URL.createObjectURL(blob);
            var a = el('a');
            var hoje = new Date();
            a.href = url;
            a.download = 'contas-busstrack-' + hoje.getFullYear() + '-' + dois(hoje.getMonth() + 1) + '-' + dois(hoje.getDate()) + '.csv';
            document.body.appendChild(a);
            a.click();
            a.remove();
            setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
            var total = linhas.length ? Number(linhas[0].total) : 0;
            aviso(total > linhas.length
                ? 'Exportadas as primeiras ' + numero(linhas.length) + ' de ' + numero(total) + ' contas.'
                : 'Exportadas ' + plural(linhas.length, 'conta', 'contas') + '.');
        }).catch(falhou).then(function () { botao.disabled = false; });
    });


    /* -----------------------------------------------------
       LINHAS
       ----------------------------------------------------- */

    // Minutos desde a meia-noite -> "07:35"; depois da meia-noite leva "+1"
    function horas(min) {
        if (min === null || min === undefined) return '—';
        var d = Math.floor(min / 1440);
        var m = min % 1440;
        return dois(Math.floor(m / 60)) + ':' + dois(m % 60) + (d ? ' +' + d : '');
    }

    function carregarLinhas() {
        return rpc('ceo_linhas_resumo').then(function (linhas) {
            var corpo = $('linhas-corpo');
            limpar(corpo);
            (linhas || []).forEach(function (l) {
                var tr = el('tr');
                var td = el('td');
                var nome = el('div', 'ceo-account__name');
                nome.appendChild(numeroDaLinha(l.numero, l.cor));
                nome.appendChild(el('span', null, l.nome));
                td.appendChild(nome);
                tr.appendChild(td);
                [numero(l.viagens_uteis), numero(l.viagens_fds), numero(l.paragens), horas(l.primeira_partida), horas(l.ultima_partida)]
                    .forEach(function (v) { tr.appendChild(el('td', 'is-num', v)); });
                corpo.appendChild(tr);
            });
            if (!linhas || !linhas.length) {
                var tr0 = el('tr');
                var td0 = el('td', 'ceo-empty', 'Ainda não há linhas.');
                td0.colSpan = 6;
                tr0.appendChild(td0);
                corpo.appendChild(tr0);
            }
            $('linhas-nota').textContent = 'Contam só as viagens ativas nos horários atuais. «+1» quer dizer depois da meia-noite.';
        });
    }


    /* -----------------------------------------------------
       ATIVIDADE
       ----------------------------------------------------- */

    // Uma frase por mudança: "Sebastião tornou CEO a Ana"
    function frase(r) {
        var quem = primeiroNome(r.ceo_nome) || 'Um CEO que já não existe';
        var alvo = r.conta_nome || 'uma conta apagada';
        var d = r.detalhe || {};
        var partes;
        if (r.acao === 'definir_cargo') {
            if (d.depois === 'CEO') partes = [{ b: quem }, ' tornou CEO a ', { b: alvo }];
            else if (!d.depois) partes = [{ b: quem }, ' tirou o cargo ' + (d.antes || '') + ' a ', { b: alvo }];
            else partes = [{ b: quem }, ' deu o cargo «' + d.depois + '» a ', { b: alvo }, d.admin ? ' (com administração)' : ''];
        } else if (r.acao === 'definir_plano') {
            partes = d.depois === 'premium'
                ? [{ b: quem }, ' deu Premium a ', { b: alvo }]
                : [{ b: quem }, ' tirou o Premium a ', { b: alvo }];
        } else if (r.acao === 'apagar_conta') {
            partes = [{ b: quem }, ' apagou a conta ', { b: alvo }];
        } else {
            partes = [{ b: quem }, ' fez uma mudança em ', { b: alvo }];
        }
        var p = el('span', 'ceo-log__text');
        partes.forEach(function (t) {
            if (t) p.appendChild(typeof t === 'string' ? document.createTextNode(t) : el('b', null, t.b));
        });
        return p;
    }

    function carregarAtividade() {
        return rpc('ceo_atividade', { p_limite: 50 }).then(function (linhas) {
            var lista = $('atividade-lista');
            limpar(lista);
            if (!linhas || !linhas.length) { lista.appendChild(el('li', 'ceo-empty', 'Ainda não há mudanças.')); return; }
            linhas.forEach(function (r) {
                var li = el('li');
                li.appendChild(frase(r));
                var quando = el('time', 'ceo-log__when', dataHora(r.quando));
                quando.setAttribute('datetime', r.quando);
                li.appendChild(quando);
                lista.appendChild(li);
            });
        });
    }


    /* -----------------------------------------------------
       Arranque: sessão -> perfil -> só o CEO vê o painel
       ----------------------------------------------------- */

    function iniciar() {
        if (!sb) { semAcesso('Sem ligação ao servidor. Verifica a internet e recarrega a página.'); return; }

        sb.auth.getSession().then(function (r) {
            var sessao = r.data && r.data.session;
            if (!sessao) { location.href = 'login.html'; return null; }
            estado.eu = sessao.user.id;
            return rpc('meu_perfil').then(function (linhas) {
                var p = linhas && linhas[0];
                if (!p || String(p.cargo || '').trim() !== 'CEO') { semAcesso(); return; }
                $('ceo-nome').textContent = primeiroNome(p.nome);
                $('ceo-a-verificar').hidden = true;
                painel.hidden = false;
                escolher(separadorDoHash(), false);
            });
        }).catch(function (e) { semAcesso((e && e.message) || ERROS.outro); });

        // Terminou a sessão noutro separador: o painel fecha logo
        sb.auth.onAuthStateChange(function (evento) {
            if (evento === 'SIGNED_OUT') semAcesso(ERROS.sessao);
        });
    }

    iniciar();
})();

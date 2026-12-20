# Base de dados do BussTrack (Supabase)

Tudo o que cria a base de dados está aqui, para se poder recriar do zero: o plano grátis do
Supabase não faz cópias de segurança e pausa ao fim de uma semana sem uso.

- Projeto: `https://ztakaiyppqqxpqcdwxmf.supabase.co` (plano Free, Londres)
- Painel: https://supabase.com/dashboard → projeto **BussTrack**
- Desenho: `PAP\Programação\Aplicação\planeamento\specs\2026-12-09-base-dados-design.md`

**Chaves:** a chave *publishable* (`sb_publishable_…`) é pública e pode ir na app e no site.
A palavra-passe da base de dados, a chave secreta (`sb_secret_…`) e a `service_role` ficam só em
`PAP\Chaves\supabase.env` (OneDrive, fora deste repositório). Nunca as ponhas aqui.

Não ponhas aqui cópias com dados reais de pessoas.

## Ficheiros

| Ficheiro | O que é |
|---|---|
| `migracoes/001_horarios.sql` | Tabelas dos horários e a função `dados_app()` que a app lê |
| `migracoes/002_contas.sql` | Perfis, favoritas e os códigos para passar a sessão do site para a app |
| `migracoes/003_operacao.sql` | Autocarros, condutores, serviço do dia e posições GPS (modo condutor) |
| `migracoes/004_ceo.sql` | Painel do CEO no site (`busstrack/ceo.html`): números, contas e o registo do que o CEO muda |
| `migracoes/005_equipa.sql` | Área da equipa no PrimeTech Hub: calendário, tarefas e avisos, só para CEOs |
| `funcoes/` | Edge Functions: `entrar-com-codigo` e `apagar-conta` |
| `testes/sql/` | Testes para colar no SQL Editor (não deixam nada na base de dados) |
| `dados/horarios.sql` | Os horários (gerado, não se edita à mão) |
| `gerar-dados.mjs` | Gera `dados/horarios.sql` a partir dos JSON da app |
| `testes/` | Testes: `node --test base-dados/testes/` (só usam a chave publishable) |
| `diagrama.mmd` | Diagrama das tabelas (Mermaid: o GitHub e o https://mermaid.live desenham-no) |

## Como colar SQL no Supabase

1. No painel, abre **SQL Editor** (ícone `>_` na barra da esquerda).
2. Carrega em **+ New query**, depois **Create a new snippet**.
3. Abre o ficheiro no VS Code, seleciona tudo (Ctrl+A), copia (Ctrl+C) e cola no editor do Supabase.
4. Carrega em **Run** (ou Ctrl+Enter). Em baixo deve aparecer **Success. No rows returned** (ou uma tabela com `OK`).
5. Se aparecer um aviso sobre "destructive operations", confirma com **Run this query**
   (os `delete` dos horários só apagam as horas e os percursos que voltam a ser postos logo a seguir).

## 1. Criar as tabelas dos horários

1. Cola e corre `migracoes/001_horarios.sql`.
2. Cola e corre `dados/horarios.sql` (é grande, ~85 KB: espera uns segundos).
3. Confirma: em **Table Editor** aparecem as tabelas `linhas` (5), `viagens` (130), `horas`, `paragens` (40)…

Para testar (no computador, na pasta do repositório):

```powershell
node --test base-dados/testes/horarios.test.mjs
```

## 2. Contas

1. Cola e corre `migracoes/002_contas.sql`.
2. Cola e corre o teste `testes/sql/002_contas.test.sql`. Tem de dar **Success. No rows returned**
   (o teste desfaz tudo no fim). Se der um erro `FALHOU: …`, envia-o.
3. **Authentication → Sign In / Providers → Email**: desliga **Confirm email** e carrega em **Save**.
   (Na fase da PAP as contas ficam ativas logo. Volta a ligar antes de publicar na Google Play.)
4. **Authentication → URL Configuration**:
   - **Site URL**: `https://sebas00nata.github.io/PrimeTechCorporate/busstrack/`
   - **Redirect URLs** → **Add URL**, uma de cada vez:
     - `https://sebas00nata.github.io/PrimeTechCorporate/busstrack/**`
     - `http://localhost:5500/**`
   - **Save**.

### Cargos da empresa (ex.: CEO)

Os cargos não se escolhem no site: dá-os o dono da base de dados, no SQL Editor.

1. A pessoa cria a conta no site (`login.html`) com o nome certo, por exemplo **Sebastião Torres**,
   e escolhe a sua palavra-passe.
2. No SQL Editor corre:
   ```sql
   select public.dar_cargo('Sebastião Torres', 'CEO', true);
   ```
   O `true` põe também a conta nos administradores (pode gerir horários, autocarros e condutores).
   Para dar só o cargo, usa `false`. Devolve o id da conta.
3. Erros possíveis: `conta_nao_encontrada` (o nome não existe, vê se a conta foi criada) e
   `nome_repetido` (há duas contas com esse nome: muda o nome de uma no Table Editor → `perfis`).

### Painel do CEO (004)

Quem tem o cargo **CEO** vê no site a página `busstrack/ceo.html` (botão "Painel do CEO" na conta).
O site não tem caixa de SQL: só chama funções `ceo_*` e cada uma começa por confirmar que a
sessão é de um CEO (`public.e_ceo()`); se não for, dá `sem_permissao`. Não há chave secreta no site.

1. Colar `migracoes/004_ceo.sql` no SQL Editor (depois da 002 e da 003).
2. Correr `testes/sql/004_ceo.test.sql`: não pode aparecer `FALHOU` nem `ERROR`.

| Função | O que faz |
|---|---|
| `ceo_resumo()` | Números da empresa: contas, novas, ativas, planos, favoritas, linhas, horários |
| `ceo_contas(pesquisa, plano, cargo, limite, inicio)` | Lista as contas (nome, email, plano, cargo, último acesso) |
| `ceo_registos_por_dia(dias)` | Contas novas por dia (até 90 dias) |
| `ceo_linhas_favoritas()` / `ceo_linhas_resumo()` | Linhas mais guardadas e viagens/paragens por linha |
| `ceo_atividade(limite)` | O que os CEOs mudaram, do mais recente para o mais antigo |
| `ceo_definir_cargo(conta, cargo, admin)` | Põe ou tira um cargo; "CEO" põe sempre nos administradores |
| `ceo_definir_plano(conta, plano)` | Muda o plano (`gratuito` ou `premium`) |
| `ceo_apagar_conta(conta)` | Apaga a conta e tudo o que é dela |

### Área da equipa no PrimeTech Hub (005)

Os CEOs entram no PrimeTech Hub com a conta do site ou da app e têm um separador **Equipa**:
calendário, tarefas e avisos partilhados. As três tabelas só se leem e escrevem com sessão de CEO
(regras de acesso com `public.e_ceo()`); as outras contas não veem nada, nem chamando a API.

1. Colar `migracoes/005_equipa.sql` no SQL Editor (depois da 004).
2. Correr `testes/sql/005_equipa.test.sql`: não pode aparecer `FALHOU` nem `ERROR`.

| Tabela / função | O que guarda |
|---|---|
| `equipa_eventos` | Reuniões, entregas, apresentações: título, tipo, início, fim, dia inteiro, onde, notas, quem vai |
| `equipa_tarefas` | Tarefas: título, estado (`por_fazer`, `em_curso`, `feito`), responsável, prazo, notas |
| `equipa_avisos` | Recados curtos (até 280 caracteres) |
| `equipa_membros()` | Os CEOs (id e nome), para escolher quem vai e o responsável |

Regras: um CEO não tira o cargo a si próprio nem apaga a própria conta (`nao_pode_a_si_proprio`),
a empresa nunca fica sem CEO (`ultimo_ceo`) e uma conta com cargo não se apaga sem o tirar primeiro
(`conta_com_cargo`). Cada mudança fica na tabela `ceo_registo` (quem, quando, o quê), que só o dono
da base de dados e as funções acima conseguem ler.

## 3. Funções do servidor (Edge Functions)

São duas: `entrar-com-codigo` (passa a sessão do site para a app) e `apagar-conta`.
Para cada uma:

1. **Edge Functions → Deploy a new function → Via Editor**.
2. Nome: exatamente `entrar-com-codigo` (ou `apagar-conta`).
3. Apaga o código de exemplo e cola o `index.ts` da pasta `funcoes/<nome>/`.
4. Carrega em **Deploy function**.
5. Na função publicada → **Settings**: desliga **Verify JWT with legacy secret** (antes chamava-se
   "Enforce JWT verification") e carrega em **Save changes**. As duas funções confirmam a sessão por dentro.

As funções usam as chaves que o Supabase lhes dá sozinho: primeiro as novas (`SUPABASE_SECRET_KEYS`,
`SUPABASE_PUBLISHABLE_KEYS`) e, se faltarem, as antigas (`SUPABASE_SERVICE_ROLE_KEY`, `SUPABASE_ANON_KEY`,
que o painel já marca como obsoletas). Não é preciso colar chave nenhuma.

Para testar é preciso um email de teste: a variável `BT_TESTE_EMAIL`, ou a linha `BT_TESTE_EMAIL=…` em
`PAP\Chaves\testes.env`. Os testes criam contas `nome+teste123…@…` e apagam-nas no fim. Com
**Confirm email** desligado não se envia email nenhum, por isso serve um domínio `.invalid`:

```powershell
$env:BT_TESTE_EMAIL = 'passageiro@busstrack-teste.invalid'; node --test base-dados/testes/sessao.test.mjs
```

Tem de dar 10 de 10.

## 4. Modo condutor e tempo real

1. Cola e corre `migracoes/003_operacao.sql`.
   Se der erro em `pg_cron`: **Database → Extensions**, procura `pg_cron`, liga-a e corre outra vez.
2. Cola e corre o teste `testes/sql/003_operacao.test.sql` → **Success. No rows returned**.

## 5. Emails (Brevo)

O envio de emails do Supabase grátis só chega aos membros da equipa do projeto. Para o
"Esqueci-me da palavra-passe" chegar a qualquer pessoa, liga-se o Brevo (grátis, ~300 emails por dia).

1. Cria conta em https://www.brevo.com (plano Free).
2. **Senders, Domains & Dedicated IPs → Senders → Add a sender**: nome `BussTrack`, o teu Gmail.
   Confirma pelo email que o Brevo te manda.
3. **SMTP & API → SMTP → Generate a new SMTP key**. Copia a chave e guarda-a em
   `PAP\Chaves\supabase.env` como `BREVO_SMTP_KEY=…`. Anota também o **Login** que aparece nessa página.
4. No Supabase: **Authentication → Emails → SMTP Settings** → liga **Enable Custom SMTP**:
   - Sender email: o teu Gmail (o mesmo do passo 2) · Sender name: `BussTrack`
   - Host: `smtp-relay.brevo.com` · Port: `587`
   - Username: o **Login** do passo 3 · Password: a chave SMTP
   - **Save changes**.
5. **Authentication → Rate Limits**: "Rate limit for sending emails" = `30` por hora → **Save**.
6. **Authentication → Emails → Templates → Reset Password**:
   - Subject: `Recuperar a palavra-passe do BussTrack`
   - Body:
     ```html
     <h2>Recuperar a palavra-passe</h2>
     <p>Pediste para mudar a palavra-passe da tua conta BussTrack.</p>
     <p><a href="{{ .ConfirmationURL }}">Escolher uma palavra-passe nova</a></p>
     <p>Se não foste tu, ignora este email: a tua palavra-passe continua igual.</p>
     ```
   - **Save changes**.

Os primeiros emails podem ir parar ao spam (são enviados em nome de um Gmail por outro servidor).

## Recriar do zero

Se o projeto do Supabase se perder (ou para fazer outro), pela ordem:

1. Criar o projeto (plano Free, região Londres) e pôr o URL e a chave publishable em
   `busstrack/js/supabase.js`, `app/BussTrack/Services/SupabaseConnection.cs` e `testes/supabase.mjs`.
2. Colar `migracoes/001_horarios.sql`, depois `dados/horarios.sql` (secção 1).
3. Colar `migracoes/002_contas.sql` e as definições de Auth (secção 2).
4. Publicar as duas Edge Functions (secção 3).
5. Colar `migracoes/003_operacao.sql` (secção 4), `migracoes/004_ceo.sql` (secção 2, Painel do CEO) e `migracoes/005_equipa.sql` (Área da equipa).
6. Configurar o Brevo (secção 5).
7. Correr os testes: `node --test base-dados/testes/` e os `testes/sql/*.test.sql`.

As contas das pessoas não se recriam: o plano Free não guarda cópias.

## Testar o site com as contas

O site corre no computador com `npx --yes http-server busstrack -p 5500 -c-1` (na pasta do repositório)
e abre em http://localhost:5500/login.html. Tem de ser a porta **5500**: é a que está nos *Redirect URLs*
do Supabase (secção 2), para os links dos emails voltarem ao computador.

## Atualizar os horários

1. Corrige o JSON em `app/BussTrack/Resources/Raw/` (pelos PDFs da Ribatejana).
2. Corre `node base-dados/gerar-dados.mjs`.
3. Cola e corre o `dados/horarios.sql` novo no SQL Editor. A versão dos horários sobe e as apps
   descarregam os horários novos da próxima vez que abrirem.

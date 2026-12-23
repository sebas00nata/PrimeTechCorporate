# PrimeTech Hub

Programa do Windows que mostra todos os projetos da PrimeTech (sites, app, base de dados, apresentação, guiões e documentação), explica cada um em linguagem simples e abre-os com um clique. Foi pensado para toda a equipa, incluindo quem não programa.

O [`PrimeTech Hub.exe`](PrimeTech%20Hub.exe) está nesta pasta (`hub/`), ao lado da lista de projetos. É um só ficheiro e corre em qualquer Windows 10/11 sem instalar nada (usa o .NET Framework 4.8, que já vem com o Windows).

## Como se usa

- Abre sempre em **ecrã inteiro**. À esquerda está a **barra lateral**, sempre à vista: o logo da PrimeTech em cima (leva ao Início), a procura, as funcionalidades de cima para baixo e, no fundo, a conta e o modo programador. Os botões para minimizar e fechar estão no canto de cima, à direita.
- O **cursor** é o pontinho azul do site, também dentro dos documentos. Nas caixas de texto fica o cursor de escrever.
- No **Início** vê-se o projeto como uma **linha de autocarro**: cada parte é uma paragem (feita, em curso ou por fazer) e o autocarro está onde o projeto vai. Por baixo estão três atalhos grandes: **Apresentar a PAP**, **Ver os sites** e **Perceber o projeto** (o [guia rápido](../documentacao/guia-rapido.md), "O projeto em 5 minutos"). A seguir vem **Em que ponto estamos**, lido da secção "Estado do projeto" do README principal, e depois os projetos em destaque.
- As **funcionalidades** da barra lateral (Sites, App, Base de dados, Apresentação, Documentação) agrupam os projetos. Cada cartão abre uma **ficha** com o que é, para que serve e como se vê.
- Os **Vídeos** são os dez vídeos do BussTrack, de 12 a 20 segundos cada. Carrega numa capa para a ver em grande e com som: espaço para parar, setas para o anterior e o seguinte, **F** para o ecrã inteiro, **M** para o som e **Esc** para fechar. Alguns aparecem também no Início, na App, na Apresentação e na Empresa. Nenhum toca sozinho.
- O separador **Glossário** explica as palavras técnicas (commit, branch, Supabase, RLS…).
- **Procurar** (ou Ctrl+F) encontra projetos e palavras do glossário. Não é preciso escrever acentos.
- O **leitor** mostra os documentos, a apresentação e os guiões dentro do Hub, ao lado da barra lateral (carregar noutra funcionalidade fecha o documento). Tem índice, letra maior ou menor (A−/A+, ou Ctrl e a roda do rato), imprimir e ligações entre documentos. Na apresentação, a tecla F põe-na em ecrã inteiro (sem a barra lateral; Esc volta).
- **Esc** volta para trás: sai do ecrã inteiro, fecha o documento, limpa a procura ou fecha a ficha.

## Ao abrir

- Aparece logo um **ecrã de carregamento** ("A abrir…"), que sai quando o Início está pronto. É uma imagem parada.
- Se um documento demorar, o leitor diz **"A abrir o documento…"** e só mostra a página quando estiver pronta. O primeiro documento demora mais do que os seguintes.
- Num PC com pouca capacidade (2 núcleos ou menos, ou menos de 5 GB de memória), o leitor só arranca quando se abre um documento. Assim o Hub gasta menos memória (uns 110 MB).
- Se o Windows avisar que protegeu o PC (o `.exe` não tem assinatura digital paga), carregar em **Mais informações** e depois em **Executar mesmo assim**, desde que o ficheiro venha deste repositório.

## Área da equipa (só CEOs)

Para organizar o trabalho dos CEOs da PrimeTech: reuniões, entregas, tarefas e avisos, iguais para todos.

- **Entrar** (no fundo da barra lateral): com o email e a palavra-passe da conta do site ou da app BussTrack. Só as contas com o cargo **CEO** passam. As outras recebem uma mensagem e não entram.
- Depois de entrar aparece o separador **Equipa**, com três partes:
  - **Calendário:** o mês com as marcações coloridas por tipo (reunião, entrega, apresentação, outro). Carrega num dia para o ver; carrega outra vez para marcar. A hora e a duração escolhem-se com setas e botões, sem escrever.
  - **Tarefas:** três colunas (Por fazer, Em curso, Feito). As setas ‹ › passam uma tarefa para a coluna ao lado. O prazo passado leva a etiqueta «Atrasada». Enquanto faltar alguma coisa do cronograma da PAP, aparece em cima **Trazer o cronograma**: cria as tarefas (com prazo, quem as faz e os nomes nas notas) e as marcações (avaliação intermédia, entrega do relatório, defesa, interrupções letivas). O que já existe não se repete. O cronograma está em [`cronograma.json`](cronograma.json).
  - **Avisos:** frases curtas (até 280 letras) para a equipa, com quem escreveu e há quanto tempo.
- No **Início** aparece **Esta semana**: quantos dias faltam para a apresentação da PAP (a marcação do tipo Apresentação), o que vem a seguir e as tarefas com prazo perto.
- **A minha conta** (carregar no nome, no fundo da barra lateral): o nome, o email e o cargo; quantas tarefas tens por acabar, quantas estão atrasadas e o que tens marcado nos próximos 7 dias; as tuas tarefas e a tua semana; e **Neste PC**: a pasta dos documentos privados, a ligação à equipa (**Atualizar**) e **Sair da conta**.
- **Sem internet**, o Hub mostra o que estava guardado, só para ver, e uma barra com **Tentar outra vez**.
- A sessão fica guardada neste PC (cifrada pelo Windows, em `%LOCALAPPDATA%\PrimeTech Hub`). A palavra-passe nunca é guardada. **Sair da conta** apaga a sessão e a cópia dos dados.

## Empresa

A funcionalidade **Empresa** junta o material da PrimeTech que se pode mostrar a toda a gente: o flyer, o cartão de visita, os fluxogramas dos sites e o guia da marca (em [`documentacao/empresa/`](../documentacao/empresa/)).

Por baixo estão os **Documentos privados**: o plano de negócios, as projeções financeiras, a componente de gestão, o relatório, a orçamentação, o cronograma e o anteprojeto. **Não estão no GitHub** (o repositório é público). Cada PC escolhe uma vez a pasta onde eles estão (por exemplo, a pasta partilhada da equipa no OneDrive), com **Escolher a pasta**. O Hub procura lá os ficheiros pelo nome e mostra a versão mais recente de cada um (PDF primeiro). Os PDF abrem dentro do Hub, os outros no programa do Windows. Os documentos pessoais (pastas `individual`, mapas de férias e afins) nunca aparecem.

**Documentos na apresentação.** Ao apresentar a PAP no Hub, os slides que citam documentos têm um botão que os abre por cima do slide (a tecla **D** mostra todos, o **Esc** volta ao slide sem sair do ecrã inteiro). Os privados só aparecem se a pasta privada tiver uma subpasta `Documentos da apresentação` com estes nomes: `Plano de Negócios.pdf`, `Projeções Financeiras.pdf`, `Orçamentação.pdf`, `Cronograma da PAP.pdf`, `Relatório da PAP.pdf` e `Resultados do questionário.pdf`. Mais nenhum ficheiro da pasta privada pode ir parar ao projetor. Para atualizar um documento, basta trocar o PDF.

Os dados vivem no Supabase, nas tabelas da migração [`005_equipa.sql`](../base-dados/migracoes/005_equipa.sql). As regras de acesso (RLS) só deixam ler e mudar a quem é CEO, por isso o Hub só leva a chave pública.

## Modo simples e modo programador

| | Modo simples (por omissão) | Modo programador |
|---|---|---|
| Site | **Ver site**, **Ler sobre isto** | + **Abrir código** (VS Code), **Pasta** |
| App | **Ler sobre isto** | + **Abrir projeto** (Visual Studio; sem ele, VS Code), **VS Code**, **Pasta** |
| Documento | **Abrir** dentro do Hub (HTML, PDF, Markdown, imagens; os outros no programa do Windows), **Ver online** | + **Pasta** |
| Barra de cima | só **Atualizar cópia**, na cópia local | modo, ramo, pasta do repositório, **Abrir pasta** |
| Falta instalar | só o WebView2 (para ver os documentos) | + VS Code, Five Server e, no modo Colaborador, Git |

O interruptor **Modo programador** fica guardado em cada PC (`%LOCALAPPDATA%\PrimeTech Hub\definicoes.txt`, com o tamanho da letra do leitor).

**Dois modos de pasta, escolhidos sozinhos:**

- **Colaborador:** o `.exe` está dentro de um clone do repositório. Abre as pastas verdadeiras, para fazer commits, e mostra o ramo atual.
- **Cópia local:** o `.exe` está sozinho. Descarrega o `main` do GitHub (sem precisar de Git) para `Documentos\PrimeTech Hub\PrimeTechCorporate`. **Atualizar cópia** descarrega outra vez (o que mudou na cópia perde-se).

**Preparar o PC:** se faltar alguma coisa, aparece uma barra com **Instalar agora**, que instala tudo com o `winget` numa janela à vista. O Visual Studio não se instala sozinho (são vários GB).

## Juntar um projeto

Acrescentar uma entrada ao [`projetos.json`](projetos.json), nesta pasta:

```json
{
  "nome": "Nome no cartão",
  "descricao": "Uma frase curta.",
  "grupo": "Sites | App | Base de dados | Apresentação e guiões | Documentação | Empresa (ou outro)",
  "tipo": "site | app | codigo | documento",
  "caminho": "pasta/ou/ficheiro (relativo à raiz, com /)",
  "abrir": "só na app: o .slnx a abrir no Visual Studio",
  "online": "opcional: endereço publicado",
  "oQueE": "ficha: o que é, em linguagem simples",
  "paraQueServe": "ficha: para que serve",
  "comoUsar": ["ficha: passos de \"Como se vê\"", "..."],
  "destaque": true,
  "inicio": "opcional: apresentar | perceber (liga o atalho do Início)"
}
```

As palavras do glossário estão em [`glossario.json`](glossario.json) (`termo`, `explicacao`, `exemplo`).

Não é preciso compilar outra vez: o Hub lê os dois ficheiros sempre que abre. O `.exe` leva também uma cópia de cada, para quando a pasta não os tiver.

## Compilar

```powershell
dotnet build hub\PrimeTechHub -c Release
```

Em Release, o `.exe` é copiado para esta pasta (`hub/PrimeTech Hub.exe`). Testes da lógica:

```powershell
dotnet test hub\PrimeTechHub.Tests
```

Para testes automáticos com a janela atrás das outras e sem roubar o foco, abrir com a variável `PRIMETECH_HUB_SEGUNDO_PLANO=1`. Com `PRIMETECH_HUB_EQUIPA_EXEMPLO=1` também, a área da equipa abre com dados de exemplo, só para ver (sem conta e sem mudar nada). Em modo de teste, a sessão fica numa pasta à parte (`%TEMP%\PrimeTech Hub (testes)`): nunca mexe na de quem usa o Hub. `PRIMETECH_HUB_PASTA_PRIVADA=<pasta>` escolhe a pasta dos documentos privados só nessa vez (não se grava).

Para medir o arranque, `PRIMETECH_HUB_MEDIR=<ficheiro>` escreve lá os milissegundos de cada passo (ecrã de carregamento, primeira imagem, leitor pronto…). Sem a variável, não faz nada.

## Como está feito

- `PrimeTechHub/Core/`: a lógica sem interface (lista, área da equipa, localizar o repositório, botões de cada tipo, Markdown, estado do README, procura sem acentos, glossário, definições, ferramentas, cópia local). Os testes usam estes mesmos ficheiros.
- `MainWindow.xaml(.cs)`: a janela, a navegação e o leitor. `MainWindow.Vistas.cs`: as páginas (Início, separadores, ficha, glossário, procura).
- Área da equipa: `Core/Supabase.cs` (entrar, renovar a sessão, pedidos), `Core/EquipaApi.cs` (ler e gravar), `Core/Calendario.cs` (datas em hora de Lisboa), `Core/Cofre.cs` (sessão e cópia cifradas). Os ecrãs estão em `MainWindow.Conta.cs` (entrar e sair), `MainWindow.ContaPagina.cs` (A minha conta) e `MainWindow.Equipa.cs` (calendário, tarefas, avisos, Esta semana, trazer o cronograma, com `Core/Cronograma.cs`).
- Empresa: `MainWindow.Empresa.cs` (documentos privados) e `Core/DocumentosPrivados.cs` (procurar na pasta escolhida, por nome, sem os documentos pessoais).
- Documentos na apresentação: `MainWindow.Apresentacao.cs` (a conversa com a página) e `Core/DocumentosApresentacao.cs` (que ficheiros se podem mostrar, e só à apresentação). Os botões e a janela estão em `documentacao/apresentacao/index.html` (lista `DOCS`).
- Arranque: `Ui/Arranque.cs` (ecrã de carregamento, com as imagens de `arranque/`, feitas pelo `arranque/gerar.ps1`), `Core/DadosHub.cs` (lê os ficheiros noutra linha de execução) e `Core/Pc.cs` (sabe se o PC é fraco). A ordem é: primeiro o ecrã, depois a conta e os programas instalados, e só no fim o leitor.
- `Ui/`: o que se vê e se repete. `IconeVetor` (ícones Tabler, licença MIT em `Ui/ICONES-LICENCA.txt`, com os desenhos em `Core/IconesDados.cs`; não dependem dos tipos de letra do Windows), `Cartao`, `LinhaProjeto` (o projeto como uma linha de autocarro), `MarcaP` (o «P» em vetor), `Reage` (como botões e caixas respondem), `LinhaErro` e o cursor em pontinho (cursor verdadeiro do Windows, sem atraso). As cores, os tamanhos de letra e os estilos estão em `App.xaml`.
- **Animações:** `Ui/Anim.cs` (as peças), `MainWindow.Transicoes.cs` (páginas, e o cartão que cresce até à ficha) e `MainWindow.Entrada.cs` (o arranque). São curtas, de entrada ou em resposta a quem usa; nada em ciclo. Desligam-se se o Windows tiver as animações desligadas, ou com `PRIMETECH_HUB_SEM_ANIMACOES=1`. Como o desenho é por software, mexem-se peças e nunca a página inteira.
- **Medir a fluidez:** com `PRIMETECH_HUB_SEGUNDO_PLANO=1` e `PRIMETECH_HUB_MEDIR_ANIMACOES=ficheiro.csv`, o Hub percorre as páginas, grava os tempos de cada animação e fecha-se.
- **Mensagens:** `MainWindow.Notas.cs`. `Mensagem(...)` mostra uma nota no canto e `Perguntar(...)` uma pergunta dentro da janela; a caixa do Windows só aparece num erro grave.
- **Aba Vídeos:** `Core/Videos.cs` (a lista: nome, frase, duração e em que páginas aparece), `MainWindow.VideosPagina.cs` (página, faixas e abrir), `Ui/CapaVideo.cs` e `Ui/LeitorVideo.cs` (o leitor). Os ficheiros estão em `videos/busstrack/` e fazem-se com `documentacao/videos-promocionais/para-hub.mjs`. Um vídeo sem ficheiro sai da lista. Os horizontais são de 1080 linhas: esticar a imagem por software tirava-lhes a fluidez em ecrã inteiro.
- **Vídeos no Início:** `MainWindow.Videos.cs`, `Ui/VideoVista.cs` e `Ui/VideoFicheiro.cs`. Ocupam o lugar à direita na faixa de cima (`PorVideoNoInicio`), que fica escondido se a cópia do projeto não tiver os vídeos. Como se fazem: [`videos/README.md`](videos/README.md).
- `DocViewer.cs`: o leitor (WebView2). As ligações dos documentos só abrem ficheiros do repositório (e os PDF da pasta privada escolhida). Nunca abrem pastas de rede nem programas. As páginas da internet abrem no browser.
- `EmbeddedAssemblies.cs`: as DLLs do WebView2 vão dentro do `.exe`. O `WebView2Loader.dll` e os dados do visualizador ficam em `%LOCALAPPDATA%\PrimeTech Hub`, nunca na pasta do repositório.
- A janela é desenhada por software (`App.xaml.cs`): nalguns PCs o WPF acelerado mostrava-a em branco.

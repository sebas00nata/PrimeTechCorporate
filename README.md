<div align="center">

<img src="site-empresa/img/logo.svg" alt="PrimeTech Corporate" height="72">

# PrimeTech Corporate · BussTrack

**Os autocarros de Samora Correia e arredores no telemóvel: linhas, paragens, horários e mapa.**

[Site da empresa](https://sebas00nata.github.io/PrimeTechCorporate/site-empresa/) ·
[Site do BussTrack](https://sebas00nata.github.io/PrimeTechCorporate/busstrack/) ·
[Apresentação](https://sebas00nata.github.io/PrimeTechCorporate/documentacao/apresentacao/)

</div>

---

Este repositório tem todo o código da PAP: a **aplicação Android** do BussTrack, os **dois sites** e a
**base de dados**. O BussTrack é o produto da PrimeTech Corporate: mostra as linhas da Ribatejana que servem
Samora Correia, Porto Alto e Arados, com os horários certos para cada dia (escolar, não escolar, fim de semana,
feriados e agosto).

## O que está em cada pasta

| Pasta | O que é | Feito com |
|---|---|---|
| [`app/`](app/) | Aplicação Android do BussTrack: Início, Autocarros, Mapa, Horários e Perfil | .NET MAUI 10, C#, Mapsui |
| [`busstrack/`](busstrack/) | Site do produto: apresentação, criar conta, entrar e painel do CEO | HTML, CSS, JavaScript |
| [`site-empresa/`](site-empresa/) | Site institucional da PrimeTech Corporate | HTML, CSS, JavaScript |
| [`base-dados/`](base-dados/) | Base de dados e servidor: tabelas, regras de acesso, funções e testes | Supabase (PostgreSQL) |
| [`documentacao/`](documentacao/) | Apresentação da PAP, kit da marca, material da empresa, código dos vídeos promocionais, fluxograma e notas técnicas | — |
| [`hub/`](hub/) | PrimeTech Hub: o programa `PrimeTech Hub.exe`, que abre todos os projetos dentro do mapa das linhas e mostra os vídeos do BussTrack, e a lista deles (`projetos.json`) | C#, WPF |

```
PrimeTechCorporate/
├── app/             aplicação Android (.NET MAUI)
├── base-dados/      Supabase: migrações SQL, Edge Functions, testes
├── busstrack/       site do BussTrack            → publicado
├── site-empresa/    site da PrimeTech Corporate  → publicado
├── documentacao/    apresentação, marca, empresa, vídeos, notas
├── hub/             PrimeTech Hub: o .exe, a lista de projetos e o código
├── index.html       entrada do GitHub Pages (abre o site da empresa)
├── .env.example     nomes das chaves precisas (sem valores)
└── .nojekyll        o GitHub Pages publica os ficheiros tal como estão
```

## Estado do projeto

<!-- estado:inicio -->
| Parte | Estado | Notas |
|---|---|---|
| App do passageiro (Início, Autocarros, Mapa, Horários, Perfil) | ✅ Feito | A ser polida |
| Linhas e horários da Ribatejana | ✅ Feito | Revistos contra os PDFs de setembro de 2026 |
| Mapa com os traçados das linhas | ✅ Feito | Mapsui, CARTO/OpenStreetMap e OSRM |
| Calendário escolar, feriados e agosto | ✅ Feito | |
| Base de dados e servidor (Supabase) | 🟡 Em curso | Horários, contas e funções a funcionar |
| Contas no site e na app | 🟡 Em curso | Criar conta no site e entrar na app já funciona |
| Administração (painel do CEO) | 🟡 Começada | Contas e cargos; gerir linhas e horários por fazer |
| Modo condutor | 🟡 Em desenho | GPS do telemóvel do condutor, na mesma app |
| Autocarros em tempo real | ⬜ Por fazer | Depende do modo condutor |
| Testes finais | ⬜ Por fazer | |
| Publicação na Google Play | ⬜ Por fazer | |

_Atualizado a 17/12/2026._
<!-- estado:fim -->

## Novidades

As últimas mudanças no projeto. Esta lista atualiza-se sozinha a cada envio para o GitHub.

<!-- novidades:inicio -->
| Data | Área | Mudança |
|---|---|---|
| 23/12/2026 | Repositório | [README: descrição atualizada das pastas do Hub e da documentação](https://github.com/sebas00nata/PrimeTechCorporate/commit/fa92455c0cdf39886f29cfd103bf68ec39819c45) |
| 23/12/2026 | PrimeTech Hub | [Hub: painéis mais fluidos ao abrir e script para medir a velocidade](https://github.com/sebas00nata/PrimeTechCorporate/commit/5f90f60c695088cf8232f7f9300c20a861393d9a) |
| 23/12/2026 | Site da empresa | [Site da empresa: código QR com o logótipo e o endereço atual](https://github.com/sebas00nata/PrimeTechCorporate/commit/b470094e77ecd30decf1c110deb5f1a76d321643) |
| 23/12/2026 | App | [App: barra e ícones novos, mapa mais nítido e páginas que deslizam ao tocar na barra](https://github.com/sebas00nata/PrimeTechCorporate/commit/2dbc2294e16dd5ee1ec30e65d6b4615b57db1ee7) |
| 23/12/2026 | PrimeTech Hub | [Hub: aba Vídeos com os dez vídeos do BussTrack e leitor próprio](https://github.com/sebas00nata/PrimeTechCorporate/commit/d6d6421383f424fe53e2d672ac6cdd295c5f7b00) |
| 23/12/2026 | Documentação | [Vídeos promocionais: código dos dez vídeos do BussTrack](https://github.com/sebas00nata/PrimeTechCorporate/commit/7b15550cfe4a69de8f25f1e12df509aa3bfca65c) |
| 22/12/2026 | PrimeTech Hub | [Hub: no Início, os nomes do mapa nunca passam para cima do texto](https://github.com/sebas00nata/PrimeTechCorporate/commit/e4ceaf00e83e1f036c37d451b15a9d8e19110fc0) |
| 22/12/2026 | PrimeTech Hub | [Hub: correções da revisão (mapa escuro na procura e nas fichas, clique no fim da abertura, horários lentos, cortina e teclas a meio da viagem)](https://github.com/sebas00nata/PrimeTechCorporate/commit/e017fe71bc069fb54112d5aab82b1ff46981db1a) |
| 22/12/2026 | PrimeTech Hub | [Hub: Início em ecrãs pequenos, cortina que abre sem animações e teste da paragem sempre à vista](https://github.com/sebas00nata/PrimeTechCorporate/commit/75d2fc8230f6b67fb877debe620297b1be7685b4) |
| 22/12/2026 | PrimeTech Hub | [Hub: o mapa abre depois da primeira imagem, crédito do OpenStreetMap sempre à vista e guia atualizado](https://github.com/sebas00nata/PrimeTechCorporate/commit/bd4bba460edb74e6c41486aa90df122d0a33a5d3) |
<!-- novidades:fim -->

## Como funciona

```mermaid
flowchart LR
    A[App Android<br/>.NET MAUI] -- horários, conta, favoritas --> S[(Supabase<br/>PostgreSQL + Auth)]
    W[Site BussTrack] -- criar conta, entrar --> S
    W -- "busstrack://entrar" --> A
    C[Painel do CEO] -- contas e cargos --> S
```

- A app lê as linhas e os horários do Supabase e guarda uma cópia para funcionar sem rede.
- A conta cria-se no site; o site abre a app já com a sessão iniciada através do link `busstrack://entrar`.
- O acesso aos dados é protegido por regras RLS no próprio PostgreSQL: a app e o site só levam a chave pública.

## Tecnologias

- **App:** .NET MAUI 10 (Android), C#, Mapsui com mapas CARTO/OpenStreetMap, traçados calculados com OSRM
- **Sites:** HTML, CSS e JavaScript sem frameworks, publicados no GitHub Pages
- **Servidor:** Supabase (PostgreSQL, Auth, Edge Functions em TypeScript)
- **Ferramentas:** Visual Studio, VS Code, Git e GitHub, draw.io

## Abrir o projeto

**Mais fácil:** abre o `hub/PrimeTech Hub.exe`. Mostra todos os projetos e abre cada um no VS Code, no Visual Studio,
no browser ou dentro do próprio Hub, e instala o que faltar no PC. Ver [`hub/README.md`](hub/README.md).

**Sites:** não precisam de instalação. Abre a pasta no VS Code e usa a extensão *Live Server* no `index.html`
de `site-empresa/` ou de `busstrack/`. Tudo o que entra no ramo `main` fica publicado em um ou dois minutos.

**App:** ver [`app/README.md`](app/README.md).

> [!IMPORTANT]
> A app tem de ser aberta pelo atalho `C:\BussTrack`. O caminho verdadeiro da pasta tem "ç" e "ã"
> (`Programação`) e a compilação para Android falha com esses caracteres.

**Base de dados:** ver [`base-dados/README.md`](base-dados/README.md), com o passo a passo para a recriar do zero.

## Chaves e segurança

> [!WARNING]
> Nenhuma chave secreta entra neste repositório. O [`.env.example`](.env.example) só diz que chaves existem;
> as verdadeiras ficam fora do repositório. A app e os sites levam apenas a chave pública do Supabase,
> protegida pelas regras RLS.

## Equipa

PAP do grupo **PrimeTech Corporate**: David Neves, Luís Oliveira, Sebastião Torres e Antônio Victor.

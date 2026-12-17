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
| [`documentacao/`](documentacao/) | Apresentação da PAP, kit da marca, fluxograma e notas técnicas | — |
| [`hub/`](hub/) | PrimeTech Hub: o programa `PrimeTech Hub.exe` que abre todos os projetos | C#, WPF |

```
PrimeTechCorporate/
├── app/             aplicação Android (.NET MAUI)
├── base-dados/      Supabase: migrações SQL, Edge Functions, testes
├── busstrack/       site do BussTrack            → publicado
├── site-empresa/    site da PrimeTech Corporate  → publicado
├── documentacao/    apresentação, marca, fluxograma, notas
├── hub/             código do PrimeTech Hub
├── PrimeTech Hub.exe  abre todos os projetos com um clique
├── projetos.json    lista de projetos do Hub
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
| 17/12/2026 | Repositório | [Corrige o comando dos testes do automatismo das novidades](https://github.com/sebas00nata/PrimeTechCorporate/commit/6ae20a43cd79c1b8edac9ba6d882461082f54ac5) |
| 17/12/2026 | Repositório | [README sempre atualizado: estado do projeto e novidades automáticas](https://github.com/sebas00nata/PrimeTechCorporate/commit/91cd90fa668a14b02976b926f9cad5910fddd5f0) |
| 17/12/2026 | Vários | [Organiza o repositório para a apresentação da PAP](https://github.com/sebas00nata/PrimeTechCorporate/commit/0d71f00c58af97ecf59afcaf9b0af9d838f97e77) |
| 17/12/2026 | Site BussTrack | [Logótipo com os "ss" em rota, adaptado ao telemóvel, e cursor em pontinho](https://github.com/sebas00nata/PrimeTechCorporate/commit/b7b072636c4d9d6f1e9f3fdee95943495a804cd4) |
| 15/12/2026 | Repositório | [Tira a pasta PAP do repositório (fica só no PC)](https://github.com/sebas00nata/PrimeTechCorporate/commit/201088ce407db6580ad6dbe3c132f6fc99436542) |
| 15/12/2026 | Repositório | [Codigo do kit de logotipo, cartao e flyer (HTML, JS e scripts)](https://github.com/sebas00nata/PrimeTechCorporate/commit/981fc5a44ea1d7468450ee6a1902957385332ac4) |
| 15/12/2026 | Documentação | [Apresentação da PAP em HTML e guião do grupo](https://github.com/sebas00nata/PrimeTechCorporate/commit/19adde2e9ce7193e993d1f16ab46ef27ca1d708c) |
| 15/12/2026 | Site da empresa | [Fotos da equipa na página Sobre nós](https://github.com/sebas00nata/PrimeTechCorporate/commit/00cc8835eb08f9883a46c29f5ad1d3549cd72fc3) |
| 15/12/2026 | Site BussTrack, Site da empresa | [Ajusta os sites a ecrãs 4K (3840x2160)](https://github.com/sebas00nata/PrimeTechCorporate/commit/b90802aec19dfeca03cbea7baf66bca749685eda) |
| 15/12/2026 | Site BussTrack, Site da empresa | [Corta a inércia ao voltar à montra e impede o site da empresa de mexer para o lado](https://github.com/sebas00nata/PrimeTechCorporate/commit/0f0c73f051988ee690d0a3d675d3abadd2da1b37) |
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

**Mais fácil:** abre o `PrimeTech Hub.exe` na raiz. Mostra todos os projetos e abre cada um no VS Code, no Visual Studio,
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

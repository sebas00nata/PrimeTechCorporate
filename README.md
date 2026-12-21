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
| [`hub/`](hub/) | PrimeTech Hub: o programa `PrimeTech Hub.exe` que abre todos os projetos, e a lista deles (`projetos.json`) | C#, WPF |

```
PrimeTechCorporate/
├── app/             aplicação Android (.NET MAUI)
├── base-dados/      Supabase: migrações SQL, Edge Functions, testes
├── busstrack/       site do BussTrack            → publicado
├── site-empresa/    site da PrimeTech Corporate  → publicado
├── documentacao/    apresentação, marca, fluxograma, notas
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
| 21/12/2026 | App | [App: boas-vindas no arranque com Entrar, Criar conta e Continuar sem conta](https://github.com/sebas00nata/PrimeTechCorporate/commit/5c2587e35ff74d84a51cfc6304cd5fdd35b8478b) |
| 20/12/2026 | PrimeTech Hub | [Hub: correções da revisão (cronograma relido antes de criar, faixa só até ser trazido, botão da conta, testes sem gravar definições)](https://github.com/sebas00nata/PrimeTechCorporate/commit/938f14bdb5b3e386a8c464e0c490d8fb3144183b) |
| 20/12/2026 | PrimeTech Hub | [Hub: README com a Empresa, A minha conta e o cronograma; exe novo](https://github.com/sebas00nata/PrimeTechCorporate/commit/e2560822dd2033eff7f5707d1072e03985ea59cb) |
| 20/12/2026 | PrimeTech Hub | [Hub: retoques visuais (rato suave na barra lateral, gradiente da marca na conta e na área CEO, números a contar)](https://github.com/sebas00nata/PrimeTechCorporate/commit/75b36702b01337e50181f7bc2db565ff41e709c0) |
| 20/12/2026 | PrimeTech Hub | [Hub: página «A minha conta» com as minhas tarefas, a minha semana e o que fica neste PC](https://github.com/sebas00nata/PrimeTechCorporate/commit/0473d589f35fab57eff41cf6b21c2e49ffd2bbdf) |
| 20/12/2026 | PrimeTech Hub | [Hub: botão para trazer o cronograma da PAP para as tarefas e o calendário](https://github.com/sebas00nata/PrimeTechCorporate/commit/817b22ce1332ce36f7914c29371455ba288337ed) |
| 20/12/2026 | PrimeTech Hub | [Hub: documentos privados na página Empresa, lidos de uma pasta do PC](https://github.com/sebas00nata/PrimeTechCorporate/commit/fddd87b93066cab76a78027f0f62e2dd16097427) |
| 20/12/2026 | PrimeTech Hub, Documentação | [Hub: secção Empresa com o flyer, o cartão, os fluxogramas e o guia da marca](https://github.com/sebas00nata/PrimeTechCorporate/commit/79d63bef81e87601f4d4ce0bce73934d35dd587d) |
| 20/12/2026 | PrimeTech Hub | [Hub: cronograma da PAP (jan-abr 2027) pronto a passar para a Equipa](https://github.com/sebas00nata/PrimeTechCorporate/commit/7f30355f8d61fb9b5272d96760f16e806e612d3c) |
| 20/12/2026 | PrimeTech Hub | [Hub: procurar os documentos de negócio numa pasta privada do PC](https://github.com/sebas00nata/PrimeTechCorporate/commit/9d68d9f03eea4d21ffe9fa213542ae65c24281ff) |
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

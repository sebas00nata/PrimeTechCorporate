# PrimeTech — PAP

Repositório com todo o código da PAP: os sites, a aplicação e a base de dados do projeto **PrimeTech / BussTrack**.

> O relatório, as apresentações e as chaves (API, palavras-passe) **não** ficam aqui — estão no OneDrive.

## Estrutura

```
PrimeTechCorporate/
├── site-empresa/   ← site da empresa PrimeTech Corporate
├── busstrack/      ← site do produto BussTrack (aplicação de autocarros em tempo real)
├── base-dados/     ← scripts SQL da base de dados (a fazer)
├── index.html      ← página inicial: abre o site da empresa
├── .nojekyll       ← diz ao GitHub Pages para publicar os ficheiros tal como estão
├── .gitignore
└── README.md
```

## Sites publicados (GitHub Pages)

- Empresa: https://sebas00nata.github.io/PrimeTechCorporate/site-empresa/
- BussTrack: https://sebas00nata.github.io/PrimeTechCorporate/busstrack/

Tudo o que for enviado para o ramo `main` fica publicado passado um ou dois minutos.

| Pasta | O que é | Veio do repositório |
|---|---|---|
| `site-empresa/` | Site institucional da PrimeTech Corporate | `sebas00nata/primetrack-corporate-website` |
| `busstrack/` | Site do BussTrack | `sebas00nata/BussTrack` |
| `app/` | Aplicação Android do BussTrack (.NET MAUI) | — |
| `base-dados/` | Estrutura e dados de teste da base de dados | — |

O histórico de commits dos dois repositórios antigos foi mantido.

## Como abrir

Os sites são HTML, CSS e JavaScript, por isso não é preciso instalar nada:

1. Abre a pasta do repositório no VS Code.
2. Abre o `index.html` de `site-empresa/` ou de `busstrack/` com a extensão **Live Server**.

## Aplicação (app/)

A aplicação é feita em .NET MAUI (Android) e abre-se no Visual Studio pelo ficheiro `app/BussTrack.slnx`.

- **Abre sempre pelo atalho `C:BussTrack` (`C:BussTrackBussTrack.slnx`).** O caminho verdadeiro tem "ç" e "ã"
  (`Programação`) e com esses caracteres a compilação para Android falha. O atalho aponta para a pasta `app/`.
- Os ficheiros gerados (`bin` e `obj`) ficam em `C:BussTrackBuild` (ver `app/Directory.Build.props`), fora do
  OneDrive, que os bloqueava.
- O emulador abre centrado no ecrã com `app/abrir-emulador.ps1`.
- O GitHub Pages também publica esta pasta, mas é só código: não há chaves nem palavras-passe.

## Chaves e palavras-passe

Nunca as ponhas no repositório. Quando o projeto precisar delas, ficam num ficheiro `.env`
(que o `.gitignore` já deixa de fora). Para mostrar que variáveis são precisas, cria um
`.env.example` só com os nomes, sem os valores.

## Equipa

- Sebas
- David
- Zuka

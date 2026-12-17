# PrimeTech Hub

Programa do Windows que mostra todos os projetos da PrimeTech (sites, app, base de dados, apresentação, guiões e documentação) e os abre com um clique.

O [`PrimeTech Hub.exe`](PrimeTech%20Hub.exe) está nesta pasta (`hub/`), ao lado da lista de projetos. É um só ficheiro e corre em qualquer Windows 10/11 sem instalar nada (usa o .NET Framework 4.8, que já vem com o Windows).

## O que faz

| Tipo | Botões |
|---|---|
| Site | **Abrir código** (VS Code), **Ver site** (endereço publicado), **Pasta** |
| App | **Abrir projeto** (Visual Studio; sem ele, VS Code), **VS Code**, **Pasta** |
| Código | **Abrir código** (VS Code), **Pasta** |
| Documento | **Abrir** dentro do Hub (HTML, PDF, Markdown, imagens; os outros no programa do Windows), **Ver online**, **Pasta** |

**Dois modos, escolhidos sozinhos:**

- **Colaborador:** o `.exe` está dentro de um clone do repositório. Abre as pastas verdadeiras, para fazer commits, e mostra o ramo atual.
- **Cópia local:** o `.exe` está sozinho. Descarrega o `main` do GitHub (sem precisar de Git) para `Documentos\PrimeTech Hub\PrimeTechCorporate`. **Atualizar cópia** descarrega outra vez (o que mudou na cópia perde-se).

**Preparar o PC:** se faltar o VS Code, a extensão Five Server, o WebView2 ou (no modo Colaborador) o Git, aparece uma barra com **Instalar agora**, que instala tudo com o `winget` numa janela à vista. O Visual Studio não se instala sozinho (são vários GB).

## Juntar um projeto

Acrescentar uma entrada ao [`projetos.json`](projetos.json), nesta pasta:

```json
{
  "nome": "Nome no cartão",
  "descricao": "Uma frase curta.",
  "grupo": "Sites | App | Base de dados | Apresentação e guiões | Documentação (ou outro)",
  "tipo": "site | app | codigo | documento",
  "caminho": "pasta/ou/ficheiro (relativo à raiz, com /)",
  "abrir": "só na app: o .slnx a abrir no Visual Studio",
  "online": "opcional: endereço publicado"
}
```

Não é preciso compilar outra vez: o Hub lê o `projetos.json` sempre que abre. O `.exe` leva também uma cópia, para quando a pasta não tiver o ficheiro.

## Compilar

```powershell
dotnet build hub\PrimeTechHub -c Release
```

Em Release, o `.exe` é copiado para esta pasta (`hub/PrimeTech Hub.exe`). Testes da lógica:

```powershell
dotnet test hub\PrimeTechHub.Tests
```

## Como está feito

- `PrimeTechHub/Core/`: a lógica sem interface (lista, localizar o repositório, botões de cada tipo, Markdown, ferramentas, cópia local). Os testes usam estes mesmos ficheiros.
- `MainWindow.xaml(.cs)`: a janela. `DocViewer.cs`: o visualizador (WebView2).
- `EmbeddedAssemblies.cs`: as DLLs do WebView2 vão dentro do `.exe`. O `WebView2Loader.dll` e os dados do visualizador ficam em `%LOCALAPPDATA%\PrimeTech Hub`, nunca na pasta do repositório.
- A janela é desenhada por software (`App.xaml.cs`): nalguns PCs o WPF acelerado mostrava-a em branco.

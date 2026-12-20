using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    /// <summary>Botões de cada cartão, no modo simples (gestão) e no modo programador.</summary>
    public class ActionsTests : IDisposable
    {
        private readonly string Root = Path.Combine(Path.GetTempPath(), "hub-acoes-" + Guid.NewGuid().ToString("N"));

        public ActionsTests()
        {
            foreach (var d in new[] { "site-empresa", "app", "base-dados", @"documentacao\apresentacao" })
                Directory.CreateDirectory(Path.Combine(Root, d));
            File.WriteAllText(Path.Combine(Root, @"app\README.md"), "# App");
            File.WriteAllText(Path.Combine(Root, @"base-dados\README.md"), "# BD");
        }

        public void Dispose() => Directory.Delete(Root, true);

        private string P(string rel) => Path.Combine(Root, rel);

        [Fact]
        public void Site_simples_so_ver_site()
        {
            var p = new Project { Nome = "Site", Tipo = "site", Caminho = "site-empresa", Online = "https://exemplo.pt/" };
            var a = ProjectActions.For(p, Root, temVisualStudio: false, programador: false);

            Assert.Equal(new[] { "Ver site" }, a.Select(x => x.Rotulo));
            Assert.Equal(ActionKind.Browser, a[0].Kind);
            Assert.True(a[0].Principal);
        }

        [Fact]
        public void Site_programador_tem_codigo_e_pasta()
        {
            var p = new Project { Nome = "Site", Tipo = "site", Caminho = "site-empresa", Online = "https://exemplo.pt/" };
            var a = ProjectActions.For(p, Root, false, programador: true);

            Assert.Equal(new[] { "Ver site", "Abrir código", "Pasta" }, a.Select(x => x.Rotulo));
            Assert.Equal(ActionKind.VsCode, a[1].Kind);
            Assert.Equal(P("site-empresa"), a[1].Alvo);
            Assert.False(a[1].Principal);
        }

        [Fact]
        public void Site_sem_endereco_ve_no_computador()
        {
            File.WriteAllText(P(@"site-empresa\index.html"), "<html></html>");
            var p = new Project { Nome = "Site", Tipo = "site", Caminho = "site-empresa" };
            var a = ProjectActions.For(p, Root, false, false);

            Assert.Equal("Ver no computador", a[0].Rotulo);
            Assert.Equal(ActionKind.Shell, a[0].Kind);
            Assert.Equal(P(@"site-empresa\index.html"), a[0].Alvo);
        }

        [Fact]
        public void App_simples_le_o_readme_no_hub()
        {
            var p = new Project { Nome = "App", Tipo = "app", Caminho = "app", Abrir = "app/BussTrack.slnx" };
            var a = ProjectActions.For(p, Root, temVisualStudio: true, programador: false);

            Assert.Equal(new[] { "Ler sobre isto" }, a.Select(x => x.Rotulo));
            Assert.Equal(ActionKind.Viewer, a[0].Kind);
            Assert.Equal(P(@"app\README.md"), a[0].Alvo);
        }

        [Fact]
        public void App_programador_com_visual_studio()
        {
            var p = new Project { Nome = "App", Tipo = "app", Caminho = "app", Abrir = "app/BussTrack.slnx" };
            var a = ProjectActions.For(p, Root, temVisualStudio: true, programador: true);

            Assert.Contains(a, x => x.Kind == ActionKind.VisualStudio && x.Alvo == P(@"app\BussTrack.slnx"));
            Assert.Contains(a, x => x.Kind == ActionKind.VsCode && x.Alvo == P("app"));
            Assert.Contains(a, x => x.Kind == ActionKind.Folder);
            Assert.Equal(1, a.Count(x => x.Principal));
        }

        [Fact]
        public void App_programador_sem_visual_studio_abre_no_vscode()
        {
            var p = new Project { Nome = "App", Tipo = "app", Caminho = "app", Abrir = "app/BussTrack.slnx" };
            var a = ProjectActions.For(p, Root, temVisualStudio: false, programador: true);
            Assert.DoesNotContain(a, x => x.Kind == ActionKind.VisualStudio);
            Assert.Contains(a, x => x.Kind == ActionKind.VsCode && x.Rotulo == "Abrir projeto");
        }

        [Fact]
        public void Pasta_sem_readme_no_modo_simples_nao_tem_botoes()
        {
            var p = new Project { Nome = "Site", Tipo = "codigo", Caminho = "site-empresa" };
            Assert.Empty(ProjectActions.For(p, Root, false, false));
            Assert.Null(ProjectActions.ReadmeOf(p, Root));
        }

        [Fact]
        public void Documento_html_abre_no_visualizador()
        {
            var p = new Project { Nome = "Guião", Tipo = "documento", Caminho = "documentacao/apresentacao/guiao.html", Online = "https://x/" };
            var a = ProjectActions.For(p, Root, false, false);

            Assert.Equal(new[] { "Abrir", "Ver online" }, a.Select(x => x.Rotulo));
            Assert.Equal(ActionKind.Viewer, a[0].Kind);
            Assert.Equal(P(@"documentacao\apresentacao\guiao.html"), a[0].Alvo);
        }

        [Fact]
        public void Documento_programador_tem_pasta()
        {
            var p = new Project { Nome = "Guião", Tipo = "documento", Caminho = "documentacao/apresentacao/guiao.html" };
            var a = ProjectActions.For(p, Root, false, true);
            Assert.Equal(P(@"documentacao\apresentacao"), a.Single(x => x.Kind == ActionKind.Folder).Alvo);
        }

        [Fact]
        public void Documento_drawio_abre_no_windows()
        {
            var p = new Project { Nome = "Fluxo", Tipo = "documento", Caminho = "documentacao/fluxo.drawio" };
            Assert.Equal(ActionKind.Shell, ProjectActions.For(p, Root, false, false)[0].Kind);
        }

        [Theory]
        [InlineData(@"..\..\Windows")]
        [InlineData("../fora")]
        [InlineData(@"C:\Windows")]
        [InlineData("a|b")]
        public void Caminho_fora_do_repositorio_ou_invalido_nao_tem_botoes(string caminho)
        {
            var p = new Project { Nome = "X", Tipo = "site", Caminho = caminho, Online = "https://x/" };
            Assert.Empty(ProjectActions.For(p, Root, false, true));
            Assert.False(ProjectActions.Exists(p, Root));
        }

        [Fact]
        public void App_com_abrir_fora_do_repositorio_nao_usa_visual_studio()
        {
            var p = new Project { Nome = "App", Tipo = "app", Caminho = "app", Abrir = @"..\x.slnx" };
            Assert.DoesNotContain(ProjectActions.For(p, Root, true, true), a => a.Kind == ActionKind.VisualStudio);
        }

        [Theory]
        [InlineData(@"C:\Windows\System32\calc.exe")]
        [InlineData("file:///C:/x.bat")]
        [InlineData("ms-settings:")]
        public void Online_que_nao_e_site_e_ignorado(string online)
        {
            var p = new Project { Nome = "S", Tipo = "site", Caminho = "site-empresa", Online = online };
            Assert.DoesNotContain(ProjectActions.For(p, Root, false, true), a => a.Kind == ActionKind.Browser);
        }

        [Theory]
        [InlineData("tools/x.bat")]
        [InlineData("tools/x.exe")]
        [InlineData("tools/x.lnk")]
        public void Documento_executavel_nunca_se_abre(string caminho)
        {
            var p = new Project { Nome = "D", Tipo = "documento", Caminho = caminho };
            Assert.Empty(ProjectActions.For(p, Root, false, false));
            Assert.DoesNotContain(ProjectActions.For(p, Root, false, true), a => a.Kind == ActionKind.Shell || a.Kind == ActionKind.Viewer);
        }
    }

    public class MarkdownTests
    {
        [Fact]
        public void Markdown_titulo_e_lista()
        {
            var html = Markdown.ToHtml("# Olá\n\n- um\n- **dois**\n\nTexto com `código`.");
            Assert.Contains(">Olá</h1>", html);
            Assert.Contains("<ul><li>um</li><li><strong>dois</strong></li></ul>", html);
            Assert.Contains("<p>Texto com <code>código</code>.</p>", html);
        }

        [Fact]
        public void Markdown_escapa_script()
        {
            var html = Markdown.ToHtml("<script>alert(1)</script> texto\n\n[x](javascript:alert(1))\n\n```\n<b>\n```");
            Assert.DoesNotContain("<script>", html);
            Assert.DoesNotContain("javascript:", html);
            Assert.DoesNotContain("<b>", html);
            Assert.Contains("&lt;script&gt;", html);
        }

        [Fact]
        public void Markdown_ligacao_segura()
        {
            Assert.Contains("<a href=\"https://exemplo.pt\">site</a>", Markdown.ToHtml("[site](https://exemplo.pt)"));
        }

        [Fact]
        public void Markdown_ligacao_com_codigo_no_nome()
        {
            Assert.Contains("<a href=\"app/\"><code>app/</code></a>", Markdown.ToHtml("[`app/`](app/)"));
        }

        [Fact]
        public void Markdown_ignora_linhas_so_com_html()
        {
            var html = Markdown.ToHtml("<div align=\"center\">\n\n<img src=\"x.svg\" alt=\"Logo\">\n\n# Título\n\n</div>");
            Assert.DoesNotContain("<div", html);
            Assert.DoesNotContain("img", html);
            Assert.Contains(">Título</h1>", html);
        }

        [Fact]
        public void Markdown_linha_horizontal()
        {
            Assert.Contains("<hr>", Markdown.ToHtml("um\n\n---\n\ndois"));
        }

        [Fact]
        public void Markdown_tabela()
        {
            var html = Markdown.ToHtml("| Pasta | O que é |\n|---|---|\n| `app/` | A app |");
            Assert.Contains("<table>", html);
            Assert.Contains("<th>Pasta</th><th>O que é</th>", html);
            Assert.Contains("<td><code>app/</code></td><td>A app</td>", html);
        }

        [Fact]
        public void Markdown_titulos_tem_id_para_o_indice()
        {
            var html = Markdown.ToHtml("## O que é a PAP?\n\n## O que é a PAP?");
            Assert.Contains("<h2 id=\"o-que-e-a-pap\">", html);
            Assert.Contains("<h2 id=\"o-que-e-a-pap-2\">", html);
        }

        [Fact]
        public void Page_tem_indice_e_base()
        {
            var html = Markdown.Page("Guia", "# Guia\n\n## Peças\n\ntexto\n\n### Sites\n\n## Estado", "file:///C:/repo/documentacao/");
            Assert.Contains("<base href=\"file:///C:/repo/documentacao/\">", html);
            Assert.Contains("<nav class=\"indice\">", html);
            Assert.Contains("<a href=\"#pecas\">Peças</a>", html);
            Assert.Contains("<a href=\"#sites\" class=\"sub\">Sites</a>", html);
            Assert.Contains("<a href=\"#estado\">Estado</a>", html);
        }

        [Fact]
        public void Markdown_aviso_do_github_fica_com_rotulo()
        {
            var html = Markdown.ToHtml("> [!IMPORTANT]\n> Abre pelo atalho.");
            Assert.Contains("<blockquote class=\"aviso\"><p><strong>Importante</strong> Abre pelo atalho.</p></blockquote>", html);
            Assert.DoesNotContain("[!IMPORTANT]", html);
        }

        [Fact]
        public void Markdown_diagrama_mermaid_vira_nota()
        {
            var html = Markdown.ToHtml("```mermaid\nflowchart LR\n A --> B\n```\n\nfim");
            Assert.DoesNotContain("flowchart", html);
            Assert.Contains("class=\"nota\"", html);
            Assert.Contains("<p>fim</p>", html);
        }

        [Fact]
        public void Page_sem_titulos_nao_tem_indice()
        {
            Assert.DoesNotContain("<nav class=\"indice\">", Markdown.Page("X", "só texto", null));
        }
    }

    public class SetupTests
    {
        [Fact]
        public void Programador_colaborador_sem_nada_pede_tudo()
        {
            var falta = Setup.Check(new ToolState(), HubMode.Colaborador, programador: true);
            Assert.Equal(new[] { "VS Code", "Extensão Five Server", "Git", "WebView2" }, falta.Select(m => m.Nome));
        }

        [Fact]
        public void Modo_simples_so_pede_o_webview2()
        {
            var falta = Setup.Check(new ToolState(), HubMode.Colaborador, programador: false);
            Assert.Equal(new[] { "WebView2" }, falta.Select(m => m.Nome));
            Assert.Empty(Setup.Check(new ToolState { WebView2 = true }, HubMode.CopiaLocal, false));
        }

        [Fact]
        public void Copia_local_nao_pede_git()
        {
            var s = new ToolState { VsCode = @"C:\code.cmd", FiveServer = true, WebView2 = true };
            Assert.Empty(Setup.Check(s, HubMode.CopiaLocal, true));
        }

        [Fact]
        public void Setup_comandos_tem_ids_e_extensao()
        {
            var falta = Setup.Check(new ToolState { WebView2 = true, Git = true }, HubMode.Colaborador, true);
            var script = Setup.BuildScript(falta, null);

            Assert.Contains("winget install --id Microsoft.VisualStudioCode -e --accept-package-agreements --accept-source-agreements", script);
            Assert.Contains("--install-extension yandeu.five-server", script);
            Assert.DoesNotContain("Git.Git", script);
        }

        [Fact]
        public void Setup_so_extensao_usa_o_code_que_existe()
        {
            var falta = new List<Missing> { Setup.FiveServerItem };
            var script = Setup.BuildScript(falta, @"C:\VS Code\bin\code.cmd");
            Assert.Contains("call \"C:\\VS Code\\bin\\code.cmd\" --install-extension yandeu.five-server", script);
            Assert.DoesNotContain("winget", script);
        }
    }
}

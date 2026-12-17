using System.Collections.Generic;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class ActionsTests
    {
        private const string Root = @"C:\repo";

        [Fact]
        public void Site_tem_codigo_site_e_pasta()
        {
            var p = new Project { Nome = "Site", Tipo = "site", Caminho = "site-empresa", Online = "https://exemplo.pt/" };
            var a = ProjectActions.For(p, Root, temVisualStudio: false);

            Assert.Equal(new[] { "Abrir código", "Ver site", "Pasta" }, a.Select(x => x.Rotulo));
            Assert.Equal(ActionKind.VsCode, a[0].Kind);
            Assert.Equal(@"C:\repo\site-empresa", a[0].Alvo);
            Assert.True(a[0].Principal);
            Assert.Equal(ActionKind.Browser, a[1].Kind);
            Assert.Equal("https://exemplo.pt/", a[1].Alvo);
            Assert.Equal(ActionKind.Folder, a[2].Kind);
        }

        [Fact]
        public void Site_sem_endereco_nao_tem_ver_site()
        {
            var p = new Project { Nome = "Site", Tipo = "site", Caminho = "s" };
            Assert.DoesNotContain("Ver site", ProjectActions.For(p, Root, false).Select(x => x.Rotulo));
        }

        [Fact]
        public void App_com_visual_studio_abre_a_solucao()
        {
            var p = new Project { Nome = "App", Tipo = "app", Caminho = "app", Abrir = "app/BussTrack.slnx" };
            var a = ProjectActions.For(p, Root, temVisualStudio: true);

            Assert.Equal(ActionKind.VisualStudio, a[0].Kind);
            Assert.Equal(@"C:\repo\app\BussTrack.slnx", a[0].Alvo);
            Assert.Contains(a, x => x.Kind == ActionKind.VsCode && x.Alvo == @"C:\repo\app" && !x.Principal);
        }

        [Fact]
        public void App_sem_visual_studio_abre_no_vscode()
        {
            var p = new Project { Nome = "App", Tipo = "app", Caminho = "app", Abrir = "app/BussTrack.slnx" };
            var a = ProjectActions.For(p, Root, temVisualStudio: false);

            Assert.Equal("Abrir projeto", a[0].Rotulo);
            Assert.Equal(ActionKind.VsCode, a[0].Kind);
            Assert.Equal(@"C:\repo\app", a[0].Alvo);
            Assert.DoesNotContain(a, x => x.Kind == ActionKind.VisualStudio);
        }

        [Fact]
        public void Documento_html_abre_no_visualizador()
        {
            var p = new Project { Nome = "Guião", Tipo = "documento", Caminho = "documentacao/apresentacao/guiao.html", Online = "https://x/" };
            var a = ProjectActions.For(p, Root, false);

            Assert.Equal(new[] { "Abrir", "Ver online", "Pasta" }, a.Select(x => x.Rotulo));
            Assert.Equal(ActionKind.Viewer, a[0].Kind);
            Assert.Equal(@"C:\repo\documentacao\apresentacao\guiao.html", a[0].Alvo);
            Assert.Equal(@"C:\repo\documentacao\apresentacao", a[2].Alvo);
        }

        [Fact]
        public void Documento_drawio_abre_no_windows()
        {
            var p = new Project { Nome = "Fluxo", Tipo = "documento", Caminho = "documentacao/fluxo.drawio" };
            Assert.Equal(ActionKind.Shell, ProjectActions.For(p, Root, false)[0].Kind);
        }

        [Theory]
        [InlineData(@"..\..\Windows")]
        [InlineData("../fora")]
        [InlineData(@"C:\Windows")]
        [InlineData("a|b")]
        public void Caminho_fora_do_repositorio_ou_invalido_nao_tem_botoes(string caminho)
        {
            var p = new Project { Nome = "X", Tipo = "site", Caminho = caminho, Online = "https://x/" };
            Assert.Empty(ProjectActions.For(p, Root, false));
            Assert.False(ProjectActions.Exists(p, Root));
        }

        [Fact]
        public void App_com_abrir_fora_do_repositorio_abre_no_vscode()
        {
            var p = new Project { Nome = "App", Tipo = "app", Caminho = "app", Abrir = @"..\x.slnx" };
            Assert.DoesNotContain(ProjectActions.For(p, Root, true), a => a.Kind == ActionKind.VisualStudio);
        }

        [Theory]
        [InlineData(@"C:\Windows\System32\calc.exe")]
        [InlineData("file:///C:/x.bat")]
        [InlineData("ms-settings:")]
        public void Online_que_nao_e_site_e_ignorado(string online)
        {
            var p = new Project { Nome = "S", Tipo = "site", Caminho = "s", Online = online };
            Assert.DoesNotContain(ProjectActions.For(p, Root, false), a => a.Kind == ActionKind.Browser);
        }

        [Theory]
        [InlineData("tools/x.bat")]
        [InlineData("tools/x.exe")]
        [InlineData("tools/x.lnk")]
        public void Documento_executavel_nunca_se_abre(string caminho)
        {
            var p = new Project { Nome = "D", Tipo = "documento", Caminho = caminho };
            var a = ProjectActions.For(p, Root, false);
            Assert.Equal(new[] { "Pasta" }, a.Select(x => x.Rotulo));
        }

        [Fact]
        public void Tipo_desconhecido_abre_como_codigo()
        {
            var p = new Project { Nome = "X", Tipo = "outro", Caminho = "base-dados" };
            var a = ProjectActions.For(p, Root, false);
            Assert.Equal(new[] { "Abrir código", "Pasta" }, a.Select(x => x.Rotulo));
        }
    }

    public class MarkdownTests
    {
        [Fact]
        public void Markdown_titulo_e_lista()
        {
            var html = Markdown.ToHtml("# Olá\n\n- um\n- **dois**\n\nTexto com `código`.");
            Assert.Contains("<h1>Olá</h1>", html);
            Assert.Contains("<ul><li>um</li><li><strong>dois</strong></li></ul>", html);
            Assert.Contains("<p>Texto com <code>código</code>.</p>", html);
        }

        [Fact]
        public void Markdown_escapa_script()
        {
            var html = Markdown.ToHtml("<script>alert(1)</script>\n\n[x](javascript:alert(1))\n\n```\n<b>\n```");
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
            Assert.DoesNotContain("div", html);
            Assert.DoesNotContain("img", html);
            Assert.Contains("<h1>Título</h1>", html);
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
    }

    public class SetupTests
    {
        [Fact]
        public void Check_colaborador_sem_nada_pede_tudo()
        {
            var falta = Setup.Check(new ToolState(), HubMode.Colaborador);
            Assert.Equal(new[] { "VS Code", "Extensão Five Server", "Git", "WebView2" }, falta.Select(m => m.Nome));
        }

        [Fact]
        public void Check_copia_local_nao_pede_git()
        {
            var s = new ToolState { VsCode = @"C:\code.cmd", FiveServer = true, WebView2 = true };
            Assert.Empty(Setup.Check(s, HubMode.CopiaLocal));
        }

        [Fact]
        public void Setup_comandos_tem_ids_e_extensao()
        {
            var falta = Setup.Check(new ToolState { WebView2 = true, Git = true }, HubMode.Colaborador);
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

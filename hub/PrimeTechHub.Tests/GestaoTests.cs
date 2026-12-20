using System;
using System.IO;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class FichaTests
    {
        [Fact]
        public void Parse_le_os_textos_da_ficha()
        {
            var c = Catalog.Parse(@"{ ""projetos"": [ { ""nome"": ""Site"", ""caminho"": ""s"",
                ""oQueE"": ""Um site."", ""paraQueServe"": ""Mostrar."", ""comoUsar"": [""Carrega em Ver site."", ""Explora.""],
                ""destaque"": true, ""inicio"": ""perceber"" } ] }");
            var p = c.Projetos.Single();

            Assert.Equal("Um site.", p.OQueE);
            Assert.Equal("Mostrar.", p.ParaQueServe);
            Assert.Equal(new[] { "Carrega em Ver site.", "Explora." }, p.ComoUsar);
            Assert.True(p.Destaque);
            Assert.Same(p, c.FindInicio("perceber"));
            Assert.Null(c.FindInicio("apresentar"));
        }

        [Fact]
        public void Projeto_sem_textos_novos_tem_listas_vazias()
        {
            var p = Catalog.Parse(@"{ ""projetos"": [ { ""nome"": ""A"", ""caminho"": ""a"" } ] }").Projetos.Single();
            Assert.NotNull(p.ComoUsar);
            Assert.Empty(p.ComoUsar);
            Assert.False(p.Destaque);
        }

        [Fact]
        public void Lista_do_hub_tem_fichas_e_os_botoes_do_inicio()
        {
            var c = Catalog.LoadDefault();
            Assert.All(c.Projetos, p => Assert.False(string.IsNullOrWhiteSpace(p.OQueE), p.Nome + " sem oQueE"));
            Assert.NotNull(c.FindInicio("apresentar"));
            Assert.NotNull(c.FindInicio("perceber"));
        }
    }

    public class ReadmeStatusTests
    {
        private const string Readme = @"# Projeto

<!-- estado:inicio -->
| Parte | Estado | Notas |
|---|---|---|
| App do passageiro | ✅ Feito | A ser polida |
| Base de dados (Supabase) | 🟡 Em curso | Horários e contas |
| Modo condutor | 🟡 Em desenho | |
| Publicação na Google Play | ⬜ Por fazer | |

_Atualizado a 17/12/2026._
<!-- estado:fim -->

Resto.";

        [Fact]
        public void Le_as_linhas_e_os_niveis()
        {
            var s = ReadmeStatus.Parse(Readme);

            Assert.Equal(4, s.Linhas.Count);
            Assert.Equal("App do passageiro", s.Linhas[0].Parte);
            Assert.Equal("Feito", s.Linhas[0].Estado);
            Assert.Equal("A ser polida", s.Linhas[0].Notas);
            Assert.Equal(StatusLevel.Feito, s.Linhas[0].Nivel);
            Assert.Equal(StatusLevel.EmCurso, s.Linhas[1].Nivel);
            Assert.Equal(StatusLevel.EmCurso, s.Linhas[2].Nivel);
            Assert.Equal(StatusLevel.PorFazer, s.Linhas[3].Nivel);
            Assert.Equal("", s.Linhas[3].Notas);
            Assert.Equal("Atualizado a 17/12/2026.", s.Atualizado);
        }

        [Theory]
        [InlineData("")]
        [InlineData("# Sem estado\n\ntexto")]
        [InlineData("<!-- estado:inicio -->\n| a |\n")]
        public void Sem_secao_ou_mal_formada_devolve_vazio(string readme)
        {
            var s = ReadmeStatus.Parse(readme);
            Assert.Empty(s.Linhas);
        }

        [Fact]
        public void Conta_os_niveis()
        {
            var s = ReadmeStatus.Parse(Readme);
            Assert.Equal(1, s.Count(StatusLevel.Feito));
            Assert.Equal(2, s.Count(StatusLevel.EmCurso));
            Assert.Equal(1, s.Count(StatusLevel.PorFazer));
        }
    }

    public class TextSearchTests
    {
        [Theory]
        [InlineData("guiao", "Guião do grupo")]
        [InlineData("GUIÃO", "guião do grupo")]
        [InlineData("apresentacao", "Apresentação da PAP")]
        [InlineData("  site  ", "Site da PrimeTech")]
        public void Encontra_sem_ligar_a_acentos_nem_maiusculas(string query, string texto)
        {
            Assert.True(TextSearch.Matches(query, texto));
        }

        [Fact]
        public void Todas_as_palavras_tem_de_aparecer_em_algum_campo()
        {
            Assert.True(TextSearch.Matches("site empresa", "Site da PrimeTech", "Site institucional da empresa."));
            Assert.False(TextSearch.Matches("site condutor", "Site da PrimeTech", "Site institucional da empresa."));
        }

        [Fact]
        public void Procura_vazia_encontra_tudo_e_campos_nulos_nao_rebentam()
        {
            Assert.True(TextSearch.Matches("", "x"));
            Assert.False(TextSearch.Matches("x", null, null));
        }
    }

    public class GlossaryTests
    {
        [Fact]
        public void Parse_le_os_termos()
        {
            var g = Glossary.Parse(@"{ ""termos"": [ { ""termo"": ""Commit"", ""explicacao"": ""Guardar."", ""exemplo"": ""Fiz um commit."" }, { ""termo"": """" } ] }");
            var t = Assert.Single(g);
            Assert.Equal("Commit", t.Termo);
            Assert.Equal("Guardar.", t.Explicacao);
            Assert.Equal("Fiz um commit.", t.Exemplo);
        }

        [Fact]
        public void Glossario_do_hub_tem_os_termos_principais_por_ordem()
        {
            var g = Glossary.LoadDefault();
            foreach (var termo in new[] { "Supabase", "GitHub", ".NET MAUI", "RLS" })
                Assert.Contains(g, t => t.Termo.StartsWith(termo, StringComparison.OrdinalIgnoreCase));
            var nomes = g.Select(t => TextSearch.Normalize(t.Termo)).ToList();
            Assert.Equal(nomes.OrderBy(n => n, StringComparer.Ordinal).ToList(), nomes);
        }

        [Fact]
        public void Glossario_mal_escrito_lanca_FormatException()
        {
            Assert.Throws<FormatException>(() => Glossary.Parse("{ não"));
        }
    }

    public class SettingsTests : IDisposable
    {
        private readonly string _file = Path.Combine(Path.GetTempPath(), "hub-def-" + Guid.NewGuid().ToString("N") + ".txt");
        public void Dispose() { if (File.Exists(_file)) File.Delete(_file); }

        [Fact]
        public void Guarda_e_le()
        {
            new Settings { Programador = true, Zoom = 1.3 }.Save(_file);
            var s = Settings.Load(_file);
            Assert.True(s.Programador);
            Assert.Equal(1.3, s.Zoom, 3);
        }

        [Fact]
        public void Sem_ficheiro_ou_estragado_usa_o_normal()
        {
            Assert.False(Settings.Load(_file).Programador);
            File.WriteAllText(_file, "lixo\nzoom=abc\nprogramador=talvez");
            var s = Settings.Load(_file);
            Assert.False(s.Programador);
            Assert.Equal(1.0, s.Zoom, 3);
        }

        [Fact]
        public void Zoom_fica_entre_limites()
        {
            Assert.Equal(Settings.ZoomMax, new Settings { Zoom = 9 }.Zoom, 3);
            Assert.Equal(Settings.ZoomMin, new Settings { Zoom = 0.1 }.Zoom, 3);
        }
    }

    public class LeitorSegurancaTests
    {
        private const string Root = @"C:\repo";

        [Theory]
        [InlineData("[x](//servidor/partilha/a.html)")]
        [InlineData(@"[x](\\servidor\partilha\a.html)")]
        [InlineData(@"[x](/\servidor/partilha)")]
        public void Markdown_nao_liga_a_pastas_de_rede(string md)
        {
            Assert.DoesNotContain("href=", Markdown.ToHtml(md));
        }

        [Fact]
        public void Markdown_ligacao_relativa_continua_a_funcionar()
        {
            Assert.Contains("href=\"../app/README.md\"", Markdown.ToHtml("[app](../app/README.md)"));
        }

        [Theory]
        [InlineData(@"C:\repo\documentacao\guia.md", true)]
        [InlineData(@"C:\repo", true)]
        [InlineData(@"C:\Users\x\Downloads\a.html", false)]
        [InlineData(@"C:\repo\..\fora.md", false)]
        [InlineData(@"C:\repo-outro\a.md", false)]
        [InlineData(@"\\servidor\partilha\a.html", false)]
        [InlineData(@"\\?\C:\repo\a.md", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void So_se_abrem_ficheiros_dentro_do_repositorio(string caminho, bool esperado)
        {
            Assert.Equal(esperado, ProjectActions.IsInside(Root, caminho));
        }
    }
}

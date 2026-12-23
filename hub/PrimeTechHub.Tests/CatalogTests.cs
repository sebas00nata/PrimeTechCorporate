using System;
using System.IO;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class CatalogTests
    {
        [Fact]
        public void Parse_le_projetos()
        {
            var c = Catalog.Parse(@"{ ""repositorio"": ""dono/repo"", ""ramo"": ""main"",
                ""projetos"": [ { ""nome"": ""Site"", ""descricao"": ""Um site"", ""grupo"": ""Sites"", ""tipo"": ""site"",
                                  ""caminho"": ""site-empresa"", ""online"": ""https://exemplo.pt/"" } ] }");

            Assert.Equal("dono/repo", c.Repositorio);
            Assert.Equal("main", c.Ramo);
            var p = Assert.Single(c.Projetos);
            Assert.Equal("Site", p.Nome);
            Assert.Equal("Um site", p.Descricao);
            Assert.Equal("Sites", p.Grupo);
            Assert.Equal("site", p.Tipo);
            Assert.Equal("site-empresa", p.Caminho);
            Assert.Equal("https://exemplo.pt/", p.Online);
        }

        [Fact]
        public void Parse_json_invalido_lanca_FormatException()
        {
            Assert.Throws<FormatException>(() => Catalog.Parse("{ isto não é json"));
            Assert.Throws<FormatException>(() => Catalog.Parse(@"{ ""projetos"": [] }"));
        }

        [Fact]
        public void Parse_ignora_projetos_sem_nome_ou_caminho()
        {
            var c = Catalog.Parse(@"{ ""projetos"": [ { ""nome"": ""A"", ""caminho"": ""a"" }, { ""nome"": ""B"" }, { ""caminho"": ""c"" } ] }");
            Assert.Equal(new[] { "A" }, c.Projetos.Select(p => p.Nome));
            Assert.Equal("sebas00nata/PrimeTechCorporate", c.Repositorio);
            Assert.Equal("main", c.Ramo);
        }

        [Fact]
        public void LoadDefault_tem_os_grupos_todos()
        {
            var grupos = Catalog.LoadDefault().Projetos.Select(p => p.Grupo).Distinct().ToList();
            foreach (var g in new[] { "Sites", "App", "Base de dados", "Apresentação e guiões", "Documentação", "Empresa" })
                Assert.Contains(g, grupos);
        }

        [Fact]
        public void Seccoes_junta_por_titulo_pela_ordem_da_lista()
        {
            var c = Catalog.Parse(@"{ ""projetos"": [
                { ""nome"": ""A"", ""caminho"": ""a"", ""seccao"": ""Um"" }, { ""nome"": ""B"", ""caminho"": ""b"", ""seccao"": ""Dois"" },
                { ""nome"": ""C"", ""caminho"": ""c"", ""seccao"": "" Um "" }, { ""nome"": ""D"", ""caminho"": ""d"" } ] }");
            var s = Catalog.Seccoes(c.Projetos).Select(x => x.Key + ":" + string.Join("", x.Select(p => p.Nome)));
            Assert.Equal(new[] { "Um:AC", "Dois:B", ":D" }, s);
        }

        [Fact]
        public void Empresa_e_Documentacao_estao_arrumadas_por_seccoes()
        {
            string Ver(string grupo) => string.Join(" / ", Catalog.Seccoes(Catalog.LoadDefault().Projetos.Where(p => p.Grupo == grupo)).Select(s => s.Key + ": " + string.Join(", ", s.Select(p => p.Nome))));
            Assert.Equal("Para mostrar e entregar: Flyer da PrimeTech, Cartão de visita / As marcas: Guia da marca PrimeTech, Guia da marca BussTrack", Ver("Empresa"));
            Assert.Equal("Perceber o projeto: Guia rápido do projeto, Sobre o repositório / Os sites por dentro: Fluxogramas dos sites, Fluxogramas para editar, Otimização dos sites", Ver("Documentação"));
        }
    }

    public class RepoLocatorTests : IDisposable
    {
        private readonly string _tmp = Path.Combine(Path.GetTempPath(), "hub-testes-" + Guid.NewGuid().ToString("N"));

        public RepoLocatorTests() => Directory.CreateDirectory(_tmp);
        public void Dispose() => Directory.Delete(_tmp, true);

        private string Sub(params string[] partes)
        {
            var d = Path.Combine(new[] { _tmp }.Concat(partes).ToArray());
            Directory.CreateDirectory(d);
            return d;
        }

        [Fact]
        public void Find_com_git_e_colaborador_com_ramo()
        {
            File.WriteAllText(Path.Combine(Sub("hub"), "projetos.json"), "{}");
            File.WriteAllText(Path.Combine(Sub(".git"), "HEAD"), "ref: refs/heads/primetech-hub\n");
            var info = RepoLocator.Find(Sub("hub", "bin"));

            Assert.Equal(_tmp, info.Root);
            Assert.Equal(HubMode.Colaborador, info.Mode);
            Assert.Equal("primetech-hub", info.Branch);
        }

        [Fact]
        public void Find_sem_git_e_copia()
        {
            File.WriteAllText(Path.Combine(Sub("hub"), "projetos.json"), "{}");
            var info = RepoLocator.Find(_tmp);
            Assert.Equal(HubMode.CopiaLocal, info.Mode);
            Assert.Null(info.Branch);
        }

        [Fact]
        public void Find_a_partir_da_pasta_do_exe_da_a_raiz()
        {
            File.WriteAllText(Path.Combine(Sub("hub"), "projetos.json"), "{}");
            Assert.Equal(_tmp, RepoLocator.Find(Path.Combine(_tmp, "hub")).Root);
        }

        [Fact]
        public void Find_ignora_projetos_json_antigo_na_raiz()
        {
            File.WriteAllText(Path.Combine(_tmp, "projetos.json"), "{}");
            Assert.Null(RepoLocator.Find(Sub("hub")));
        }

        [Fact]
        public void LoadFrom_le_o_projetos_json_de_hub()
        {
            File.WriteAllText(Path.Combine(Sub("hub"), "projetos.json"), "{\"projetos\":[{\"nome\":\"X\",\"caminho\":\"x\"}]}");
            var c = Catalog.LoadFrom(_tmp, out var aviso);
            Assert.Null(aviso);
            Assert.Equal("X", c.Projetos.Single().Nome);
        }

        [Fact]
        public void Find_sem_projetos_json_devolve_null()
        {
            Assert.Null(RepoLocator.Find(Sub("vazio")));
        }

        [Fact]
        public void Replace_com_ficheiro_aberto_nao_estraga_a_copia_antiga()
        {
            var destino = Sub("copia");
            File.WriteAllText(Path.Combine(Sub("copia", "site"), "index.html"), "antigo");
            File.WriteAllText(Path.Combine(destino, "a.txt"), "antigo");
            var novo = Sub("novo");
            File.WriteAllText(Path.Combine(novo, "a.txt"), "novo");

            using (File.Open(Path.Combine(destino, "site", "index.html"), FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.Throws<CopyInUseException>(() => LocalCopy.Replace(novo, destino));

            Assert.Equal("antigo", File.ReadAllText(Path.Combine(destino, "a.txt")));
            Assert.Equal("antigo", File.ReadAllText(Path.Combine(destino, "site", "index.html")));
        }

        [Fact]
        public void Replace_se_a_nova_falhar_repoe_a_antiga()
        {
            var destino = Sub("copia3");
            File.WriteAllText(Path.Combine(destino, "a.txt"), "antigo");
            var naoExiste = Path.Combine(_tmp, "nao-existe");

            Assert.Throws<CopyInUseException>(() => LocalCopy.Replace(naoExiste, destino));

            Assert.Equal("antigo", File.ReadAllText(Path.Combine(destino, "a.txt")));
            Assert.False(Directory.Exists(destino + ".antiga"));
        }

        [Fact]
        public void Replace_troca_a_copia()
        {
            var destino = Sub("copia2");
            File.WriteAllText(Path.Combine(destino, "velho.txt"), "x");
            var novo = Sub("novo2");
            File.WriteAllText(Path.Combine(novo, "a.txt"), "novo");

            LocalCopy.Replace(novo, destino);

            Assert.Equal("novo", File.ReadAllText(Path.Combine(destino, "a.txt")));
            Assert.False(File.Exists(Path.Combine(destino, "velho.txt")));
            Assert.False(Directory.Exists(novo));
        }

        [Fact]
        public void Find_git_ficheiro_worktree()
        {
            var gitDir = Sub("principal", ".git", "worktrees", "hub");
            File.WriteAllText(Path.Combine(gitDir, "HEAD"), "ref: refs/heads/outro-ramo");
            var wt = Sub("wt");
            File.WriteAllText(Path.Combine(Sub("wt", "hub"), "projetos.json"), "{}");
            File.WriteAllText(Path.Combine(wt, ".git"), "gitdir: " + gitDir);

            var info = RepoLocator.Find(wt);
            Assert.Equal(HubMode.Colaborador, info.Mode);
            Assert.Equal("outro-ramo", info.Branch);
        }
    }
}

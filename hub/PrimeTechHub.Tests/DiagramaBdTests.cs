using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class DiagramaBdTests
    {
        private static string Raiz([CallerFilePath] string eu = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(eu), "..", ".."));

        private static readonly DiagramaBd Bd = DiagramaBd.LerDe(Raiz());

        [Fact]
        public void LeTabelasCamposELigacoes()
        {
            var d = DiagramaBd.Ler("erDiagram\r\n    a {\r\n        text id PK \"x\"\r\n        int n\r\n    }\r\n    %% nota\r\n    b {\r\n    }\r\n    a ||--o{ b : \"tem\"\r\n");
            Assert.Equal(new[] { "a", "b" }, d.Tabelas.Select(t => t.Nome));
            Assert.Equal(new[] { "id", "n" }, d.Tabelas[0].Campos);
            Assert.Equal("a tem b", d.Ligacoes.Select(l => l.De + " " + l.Verbo + " " + l.Para).Single());
            Assert.Equal(new[] { "a" }, d.LigadasA("b"));
        }

        /// <summary>A página não pode mostrar uma tabela que a base de dados não tem.</summary>
        [Fact]
        public void AsTabelasDoDiagramaExistemNoSql()
        {
            var sql = string.Join("\n", Directory.GetFiles(Path.Combine(Raiz(), "base-dados", "migracoes"), "*.sql").Select(File.ReadAllText));
            foreach (var t in Bd.Tabelas.Where(t => t.Nome != "auth_users"))
                Assert.True(Regex.IsMatch(sql, @"create\s+table\s+(if\s+not\s+exists\s+)?(public\.)?" + t.Nome + @"\b", RegexOptions.IgnoreCase), t.Nome);
            Assert.Contains("auth.users", sql);
        }

        [Fact]
        public void TodasTemLugarEExplicacao()
        {
            Assert.Equal(Bd.Tabelas.Select(t => t.Nome).OrderBy(n => n), TabelasExplicadas.Todas.Keys.OrderBy(n => n));
            Assert.Equal(TabelasExplicadas.Todas.Count, TabelasExplicadas.Todas.Values.Select(v => (v.Coluna, v.Linha)).Distinct().Count());
            Assert.All(TabelasExplicadas.Todas.Values, v => Assert.True(v.Coluna < TabelasExplicadas.Colunas && v.Linha < TabelasExplicadas.Linhas));
        }

        [Fact]
        public void AsLigacoesSaoEntreTabelasQueExistem()
        {
            Assert.NotEmpty(Bd.Ligacoes);
            Assert.All(Bd.Ligacoes, l => Assert.True(Bd.Tabelas.Any(t => t.Nome == l.De) && Bd.Tabelas.Any(t => t.Nome == l.Para), l.De + "–" + l.Para));
        }

        /// <summary>Uma linha que passasse por cima de uma tabela parecia ligada a ela.</summary>
        [Fact]
        public void NenhumaLigacaoPassaPorCimaDeOutraTabela()
        {
            foreach (var l in Bd.Ligacoes)
            {
                var a = TabelasExplicadas.Todas[l.De];
                var b = TabelasExplicadas.Todas[l.Para];
                foreach (var o in TabelasExplicadas.Todas.Where(o => o.Key != l.De && o.Key != l.Para))
                {
                    double dx = b.Coluna - a.Coluna, dy = b.Linha - a.Linha, x = o.Value.Coluna - a.Coluna, y = o.Value.Linha - a.Linha;
                    double t = (x * dx + y * dy) / (dx * dx + dy * dy);
                    double longe = System.Math.Abs(x * dy - y * dx) / System.Math.Sqrt(dx * dx + dy * dy);
                    Assert.False(t > 0 && t < 1 && longe < 0.3, l.De + "–" + l.Para + " passa por " + o.Key);
                }
            }
        }

        [Fact]
        public void SemDiagramaNaoHaDesenho() => Assert.Null(DiagramaBd.LerDe(Path.GetTempPath()));
    }
}

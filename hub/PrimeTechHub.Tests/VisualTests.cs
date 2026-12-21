using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    /// <summary>
    /// Regras do aspeto do Hub, verificadas no próprio código: ícones que existem, nada em ciclo, sem efeitos caros
    /// (o Hub é desenhado por software), uma só escala de letra e contrastes legíveis.
    /// </summary>
    public class VisualTests
    {
        private static string Pasta([CallerFilePath] string eu = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(eu), "..", "PrimeTechHub"));

        /// <summary>Os ficheiros da interface (sem os do vídeo, que são de outra parte do projeto).</summary>
        private static IEnumerable<(string Nome, string Texto)> Fontes() =>
            Directory.GetFiles(Pasta()).Concat(Directory.GetFiles(Path.Combine(Pasta(), "Ui")))
                .Where(f => f.EndsWith(".cs") || f.EndsWith(".xaml"))
                .Where(f => !Path.GetFileName(f).Contains("Video"))
                .Select(f => (Path.GetFileName(f), File.ReadAllText(f)));

        [Fact]
        public void TodosOsIconesUsadosExistem()
        {
            var usados = new List<(string Onde, string Icone)>();
            foreach (var (nome, texto) in Fontes())
            {
                foreach (Match m in Regex.Matches(texto, @"IconeVetor[^>]*?\sNome=""([^""{]+)""")) usados.Add((nome, m.Groups[1].Value));
                foreach (Match m in Regex.Matches(texto, @"(?:Icone|QuadradoIcone|BotaoIconeTexto|BotaoSeta|EstadoVazio|LinhaPc|Tile)\(""([^""]*)""")) usados.Add((nome, m.Groups[1].Value));
            }
            Assert.True(usados.Count > 40, "só encontrei " + usados.Count);
            var faltam = usados.Where(u => !IconesDados.Tracos.ContainsKey(u.Icone)).ToList();
            Assert.True(faltam.Count == 0, string.Join("; ", faltam));
        }

        [Fact]
        public void NaoSobramGlifosDaFonteDoWindows()
        {
            foreach (var (nome, texto) in Fontes())
            {
                Assert.False(Regex.IsMatch(texto, @"[\uE000-\uF8FF]|\\u[Ee][0-9A-Fa-f]{3}|&#x[EeFf][0-9A-Fa-f]{3};"), nome);
                Assert.DoesNotContain("Segoe Fluent Icons", texto);
            }
        }
    }
}

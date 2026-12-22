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
                foreach (Match m in Regex.Matches(texto, @"(?:Icone|QuadradoIcone|BotaoIconeTexto|BotaoSeta|EstadoVazio|LinhaPc|BotaoInicio)\(""([^""]*)""")) usados.Add((nome, m.Groups[1].Value));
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

        [Fact]
        public void NadaEmCiclo()
        {
            foreach (var (nome, texto) in Fontes())
                Assert.False(Regex.IsMatch(texto, @"RepeatBehavior|<Storyboard|new Storyboard"), nome);
        }

        [Fact]
        public void SemEfeitosCaros()
        {
            foreach (var (nome, texto) in Fontes())
                Assert.False(Regex.IsMatch(texto, @"DropShadowEffect|BlurEffect|BitmapCache\b"), nome);
        }

        [Fact]
        public void SoTamanhosDaEscala()
        {
            var escala = new HashSet<string> { "12", "13", "14", "16", "18", "22", "28", "40", "52" };
            var fora = new List<string>();
            foreach (var (nome, texto) in Fontes())
            {
                foreach (Match m in Regex.Matches(texto, @"FontSize\s*=\s*""?([\d.]+)|Property=""FontSize"" Value=""([\d.]+)|,\s*([\d.]+),\s*""(?:Texto|TextoSuave|Aviso|Erro|Destaque|Verde)""|\?\s*([\d.]+)\s*:\s*([\d.]+),\s*""(?:Texto|Verde)"""))
                    for (int g = 1; g <= 5; g++)
                        if (m.Groups[g].Success && !escala.Contains(m.Groups[g].Value)) fora.Add(nome + ": " + m.Value.Trim());
            }
            Assert.True(fora.Count == 0, string.Join("\n", fora));
        }

        [Fact]
        public void SoOErroGraveUsaMessageBox()
        {
            foreach (var (nome, texto) in Fontes().Where(f => f.Nome != "App.xaml.cs"))
                Assert.False(Regex.IsMatch(texto, @"MessageBox\b|MessageBoxImage"), nome);
        }

        [Theory]
        // Texto: 4,5:1
        [InlineData("Texto", "Fundo", 4.5)]
        [InlineData("Texto", "CartaoHover", 4.5)]
        [InlineData("TextoSuave", "Fundo", 4.5)]
        [InlineData("TextoSuave", "FundoAlto", 4.5)]
        [InlineData("TextoSuave", "Cartao", 4.5)]
        [InlineData("TextoSuave", "CartaoHover", 4.5)]
        [InlineData("Ajuda", "CaixaFundo", 4.5)]
        [InlineData("DesligadoTexto", "DesligadoFundo", 4.5)]
        [InlineData("DesligadoTexto", "Cartao", 4.5)]
        [InlineData("DesligadoTexto", "FundoAlto", 4.5)]
        [InlineData("SobreDestaque", "Destaque", 4.5)]
        [InlineData("SobreDestaque", "DestaquePremido", 4.5)]
        [InlineData("Erro", "FundoAlto", 4.5)]
        [InlineData("Erro", "Cartao", 4.5)]
        [InlineData("Aviso", "Cartao", 4.5)]
        [InlineData("AtrasadaTexto", "AtrasadaFundo", 4.5)]
        // Contornos de controlos e sinais que só se veem pela cor: 3:1
        [InlineData("Contorno", "CaixaFundo", 3)]
        [InlineData("Contorno", "FundoAlto", 3)]
        [InlineData("Contorno", "Cartao", 3)]
        [InlineData("Cinza", "Cartao", 3)]
        [InlineData("Rolagem", "Fundo", 3)]
        public void Contrastes(string cor, string fundo, double minimo)
        {
            string app = File.ReadAllText(Path.Combine(Pasta(), "App.xaml"));
            double c = Contraste(CorDe(app, cor), CorDe(app, fundo));
            Assert.True(c >= minimo, $"{cor} sobre {fundo}: {c:0.00}");
        }

        /// <summary>Uma cor escrita à mão num estilo escapava ao teste dos contrastes.</summary>
        [Fact]
        public void TextoDosEstilosUsaCoresComNome() =>
            Assert.Empty(Regex.Matches(File.ReadAllText(Path.Combine(Pasta(), "App.xaml")), "Property=\"Foreground\" Value=\"#[0-9A-Fa-f]+\"").Cast<Match>().Select(m => m.Value));

        /// <summary>Um erro não pode sair sozinho do ecrã: só as informações é que saem.</summary>
        [Fact]
        public void ErrosFicamAteSeremFechados() =>
            Assert.Empty(Directory.GetFiles(Pasta(), "MainWindow*.cs").SelectMany(f => File.ReadAllLines(f))
                .Where(l => Regex.IsMatch(l, @"\bMensagem\((e|ex)\.Message\)|\bMensagem\(porque\)|\bMensagem\(SupabaseErro(?!.*TipoNota)")).Select(l => l.Trim()));

        private static string CorDe(string app, string chave)
        {
            var m = Regex.Match(app, "x:Key=\"" + chave + "\" Color=\"#([0-9A-Fa-f]{6})\"");
            Assert.True(m.Success, "falta a cor " + chave);
            return m.Groups[1].Value;
        }

        private static double Contraste(string a, string b)
        {
            double x = Luz(a), y = Luz(b);
            return (System.Math.Max(x, y) + 0.05) / (System.Math.Min(x, y) + 0.05);
        }

        private static double Luz(string hex)
        {
            double Canal(int i)
            {
                double v = System.Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0;
                return v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Canal(0) + 0.7152 * Canal(2) + 0.0722 * Canal(4);
        }
    }
}

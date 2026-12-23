using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class VideosTests
    {
        private static string Raiz([CallerFilePath] string eu = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(eu), "..", ".."));

        [Fact]
        public void EstaoTodosNoProjetoSemRepetidos()
        {
            var v = Videos.Ler(Raiz());
            Assert.Equal(11, v.Count);
            Assert.Equal(11, v.Select(x => x.Id).Distinct().Count());
            Assert.Equal(11, v.Select(x => x.Nome).Distinct().Count());
            Assert.All(v, x => Assert.False(string.IsNullOrWhiteSpace(x.Frase)));
            Assert.All(v, x => Assert.Equal(x.Horizontal, x.CapaLarga != null));
        }

        [Fact]
        public void DuracaoEMedidasSaoAsDoFicheiro()
        {
            foreach (var v in Videos.Ler(Raiz()))
            {
                var (segundos, largura, altura) = LerMp4(v.Mp4);
                Assert.True(Math.Abs(segundos - v.Segundos) < 0.3, v.Id + ": " + segundos);
                Assert.Equal(v.Horizontal ? (1920, 1080) : (720, 1280), (largura, altura));
            }
        }

        /// <summary>O comercial abre a página, em destaque, com a capa larga; os dez vídeos curtos enchem a grelha.</summary>
        [Fact]
        public void OComercialVemEmDestaque()
        {
            var v = Videos.Ler(Raiz());
            Assert.Equal("treze-minutos", Videos.Destaque(v)?.Id);
            Assert.NotNull(v[0].CapaLarga);
            Assert.Null(Videos.Destaque(v.Skip(1).ToList())); // sem o comercial, a página fica só com a grelha
            Assert.Null(Videos.Destaque(v.Take(0).ToList()));
        }

        /// <summary>Vão para o GitHub e para a cópia local de cada PC: têm de continuar pequenos.</summary>
        [Fact]
        public void PesamPouco()
        {
            long total = new DirectoryInfo(Path.Combine(Raiz(), "hub", "videos", "busstrack")).GetFiles().Sum(f => f.Length);
            Assert.True(total < 15_000_000, total.ToString());
        }

        [Fact]
        public void CadaPaginaMostraOsSeus()
        {
            var v = Videos.Ler(Raiz());
            string Ids(string pagina) => string.Join(",", Videos.Da(v, pagina).Select(x => x.Id));
            Assert.Equal("a-corrida,o-papel,um-dia-na-leziria", Ids("inicio"));
            Assert.Equal("o-produto,sem-rede,a-seguir", Ids("App"));
            Assert.Equal("os-numeros", Ids("Apresentação e guiões"));
            Assert.Equal("feito-ca", Ids("Empresa"));
            Assert.Equal("", Ids("Sites"));
        }

        [Fact]
        public void SoOsCeosVeemOsVideos()
        {
            var v = Videos.Ler(Raiz());
            Assert.Empty(Videos.Para(v, ceo: false));
            Assert.Equal(v, Videos.Para(v, ceo: true));
        }

        [Fact]
        public void SemFicheiroSaiDaLista()
        {
            var raiz = Path.Combine(Path.GetTempPath(), "videos-" + Guid.NewGuid().ToString("N"));
            var pasta = Directory.CreateDirectory(Path.Combine(raiz, "hub", "videos", "busstrack")).FullName;
            try
            {
                Assert.Empty(Videos.Ler(raiz));
                File.WriteAllText(Path.Combine(pasta, "a-corrida.mp4"), "x");
                Assert.Empty(Videos.Ler(raiz)); // sem capa não há onde carregar
                File.WriteAllText(Path.Combine(pasta, "a-corrida.jpg"), "x");
                var so = Videos.Ler(raiz);
                Assert.Equal("a-corrida", Assert.Single(so).Id);
                Assert.Equal("a-corrida", Assert.Single(Videos.Da(so, "inicio")).Id);
                Assert.Empty(Videos.Da(so, "App"));
            }
            finally { Directory.Delete(raiz, true); }
        }

        [Fact]
        public void VizinhosParamNasPontas()
        {
            var v = Videos.Ler(Raiz());
            Assert.Null(Videos.Vizinho(v, v[0], -1));
            Assert.Same(v[1], Videos.Vizinho(v, v[0], 1));
            Assert.Same(v[9], Videos.Vizinho(v, v[10], -1));
            Assert.Null(Videos.Vizinho(v, v[10], 1));
        }

        [Theory]
        [InlineData(0, "0:00")]
        [InlineData(9.94, "0:09")]
        [InlineData(20, "0:20")]
        [InlineData(75.2, "1:15")]
        [InlineData(-1, "0:00")]
        public void TempoComoNumRelogio(double segundos, string esperado) => Assert.Equal(esperado, Videos.Tempo(segundos));

        [Theory]
        [InlineData("corrida", "a-corrida")]
        [InlineData("numeros", "os-numeros")]
        [InlineData("lezíria", "um-dia-na-leziria")]
        [InlineData("comercial", "treze-minutos")]
        public void AProcuraEncontraOs(string q, string id) => Assert.Contains(Videos.Ler(Raiz()), v => v.Id == id && Videos.Matches(v, q));

        [Fact]
        public void ProcurarVideoMostraTodos() => Assert.All(Videos.Ler(Raiz()), v => Assert.True(Videos.Matches(v, "vídeo")));

        /// <summary>A duração (mvhd) e as medidas (tkhd do vídeo) escritas no próprio ficheiro.</summary>
        private static (double Segundos, int Largura, int Altura) LerMp4(string caminho)
        {
            var b = File.ReadAllBytes(caminho);
            uint Num(int i) => (uint)(b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]);
            int Achar(string nome, int de)
            {
                for (int i = de; i < b.Length - 4; i++) if (b[i] == nome[0] && b[i + 1] == nome[1] && b[i + 2] == nome[2] && b[i + 3] == nome[3]) return i + 4;
                return -1;
            }
            int m = Achar("mvhd", 0);
            double s = Num(m + 16) / (double)Num(m + 12);
            for (int t = Achar("tkhd", 0); t > 0; t = Achar("tkhd", t))
                if (Num(t + 76) != 0) return (s, (int)(Num(t + 76) >> 16), (int)(Num(t + 80) >> 16));
            return (s, 0, 0);
        }
    }
}

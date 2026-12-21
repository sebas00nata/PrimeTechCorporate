using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class DesempenhoTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "hub-desempenho-" + Guid.NewGuid().ToString("N"));

        public DesempenhoTests() => Directory.CreateDirectory(Path.Combine(_dir, "hub"));
        public void Dispose() => Directory.Delete(_dir, true);

        [Theory]
        [InlineData(2, 8, true)]     // portátil antigo de 2 núcleos
        [InlineData(4, 3.8, true)]   // "4 GB"
        [InlineData(4, 7.8, false)]
        [InlineData(12, 14, false)]
        [InlineData(0, 0, false)]    // sem saber, trata-se como um PC normal
        public void Sabe_quando_o_PC_e_fraco(int nucleos, double gb, bool fraco) => Assert.Equal(fraco, Pc.EhFraco(nucleos, gb));

        [Fact]
        public void Dados_leem_se_da_pasta()
        {
            File.WriteAllText(Path.Combine(_dir, "hub", "projetos.json"), "{\"projetos\":[{\"nome\":\"Um\",\"caminho\":\"um\"}]}");
            File.WriteAllText(Path.Combine(_dir, "README.md"), "<!-- estado:inicio -->\n| a | b |\n|---|---|\n| App | ✅ Feito |\n<!-- estado:fim -->");
            var d = DadosHub.Ler(_dir);
            Assert.Null(d.Aviso);
            Assert.Equal("Um", d.Catalogo.Projetos.Single().Nome);
            Assert.Equal(1, d.Estado.Count(StatusLevel.Feito));
        }

        [Fact]
        public void Pasta_sem_ficheiros_usa_o_que_vem_no_exe()
        {
            var d = DadosHub.Ler(_dir);
            Assert.NotNull(d.Aviso);
            Assert.NotEmpty(d.Catalogo.Projetos);
            Assert.NotEmpty(d.Glossario);
            Assert.NotNull(d.Cronograma);
            Assert.Empty(d.Estado.Linhas);
        }

        [Fact]
        public void Leitura_inicial_encontra_o_repositorio_a_partir_da_pasta_do_exe()
        {
            File.WriteAllText(Path.Combine(_dir, "hub", "projetos.json"), "{\"projetos\":[{\"nome\":\"Um\",\"caminho\":\"um\"}]}");
            var l = LeituraInicial.Ler(Path.Combine(_dir, "hub"));
            Assert.Equal(_dir, l.Repo.Root);
            Assert.Equal("Um", l.Dados.Catalogo.Projetos.Single().Nome);
        }

        [Fact]
        public async Task Copiar_conta_os_bytes_e_fica_igual()
        {
            var dados = Enumerable.Range(0, 200000).Select(i => (byte)i).ToArray();
            long ultimo = 0;
            using (var destino = new MemoryStream())
            {
                await LocalCopy.CopiarAsync(new MemoryStream(dados), destino, n => ultimo = n, TimeSpan.FromSeconds(5));
                Assert.Equal(dados, destino.ToArray());
            }
            Assert.Equal(dados.Length, ultimo);
        }

        [Fact]
        public async Task Copiar_desiste_se_a_internet_parar()
        {
            await Assert.ThrowsAsync<IOException>(() =>
                LocalCopy.CopiarAsync(new ParadoStream(), new MemoryStream(), null, TimeSpan.FromMilliseconds(100)));
        }

        /// <summary>Uma ligação que nunca mais responde.</summary>
        private sealed class ParadoStream : MemoryStream
        {
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => new TaskCompletionSource<int>().Task;
        }
    }
}

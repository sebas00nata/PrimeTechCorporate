using System;
using System.IO;
using System.Linq;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class IconeTests
    {
        /// <summary>Barra de tarefas, atalhos e Explorador pedem tamanhos diferentes: sem o tamanho certo o Windows estica outro e fica desfocado.</summary>
        [Fact]
        public void IconeTemTodosOsTamanhos()
        {
            var pasta = AppDomain.CurrentDomain.BaseDirectory;
            while (pasta != null && !File.Exists(Path.Combine(pasta, "PrimeTechHub", "icone.ico"))) pasta = Path.GetDirectoryName(pasta);
            Assert.NotNull(pasta);
            var b = File.ReadAllBytes(Path.Combine(pasta, "PrimeTechHub", "icone.ico"));
            var tamanhos = Enumerable.Range(0, BitConverter.ToUInt16(b, 4)).Select(i => b[6 + 16 * i] == 0 ? 256 : b[6 + 16 * i]).OrderBy(x => x);
            Assert.Equal(new[] { 16, 20, 24, 32, 40, 48, 64, 256 }, tamanhos);
        }
    }
}

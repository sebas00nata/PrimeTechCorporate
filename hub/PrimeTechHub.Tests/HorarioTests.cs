using System;
using System.IO;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class HorarioTests
    {
        private static string Raiz()
        {
            var d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "base-dados"))) d = d.Parent;
            return d.FullName;
        }

        private static Horario Um(string dias, string nota, params string[] horas) => Horario.Ler(
            "{\"lines\":[{\"number\":\"901\",\"tables\":[{\"days\":\"" + dias + "\",\"stops\":[\"Coruche (Terminal)\",\"Benavente (Igreja)\",\"Porto Alto\",\"Lisboa (Campo Grande)\"],\"trips\":[{\"t\":["
            + string.Join(",", horas.Select(h => h == null ? "null" : "\"" + h + "\"")) + "]" + (nota == null ? "" : ",\"note\":\"" + nota + "\"") + "}]}]}]}");

        private static readonly DateTime Quarta = new DateTime(2026, 11, 18), Sabado = new DateTime(2026, 11, 21);

        [Fact]
        public void HorariosDaApp_LeemSeTodos()
        {
            var h = Horario.LerDe(Raiz());
            Assert.Equal(130, h.Viagens);
            Assert.NotEmpty(h.NaEstrada(new DateTime(2026, 11, 18, 8, 0, 0)));
        }

        [Fact]
        public void DizEntreQueParagensVai_ESaltaAsQueNaoServe()
        {
            var a = Assert.Single(Um("uteis", null, "08:00", null, "09:00", "10:00").NaEstrada(Quarta.AddHours(8.25)));
            Assert.Equal(("901", "Coruche", "Lisboa", "Coruche (Terminal)", "Porto Alto"), (a.Linha, a.Partida, a.Chegada, a.Ultima, a.Proxima));
            Assert.Equal(0.25, a.Andou, 6);
            Assert.Equal(45, a.MinutosAteProxima);
        }

        [Theory]
        [InlineData("07:59", 0)]
        [InlineData("08:00", 1)]
        [InlineData("09:59", 1)]
        [InlineData("10:00", 0)]
        public void SoContaEntreAPartidaEAChegada(string hora, int quantos) =>
            Assert.Equal(quantos, Um("uteis", null, "08:00", "08:30", "09:00", "10:00").NaEstrada(Quarta + TimeSpan.Parse(hora)).Count);

        [Fact]
        public void DepoisDaMeiaNoite_AindaVaiNaEstrada()
        {
            var h = Um("uteis", null, "23:30", "23:50", "00:10", "00:40");
            var a = Assert.Single(h.NaEstrada(Quarta.AddDays(1).AddMinutes(20)));
            Assert.Equal("Porto Alto", a.Ultima);
            Assert.Empty(h.NaEstrada(Quarta.AddMinutes(-1).AddDays(-2))); // segunda às 23:59 de domingo: não é dia útil
        }

        [Fact]
        public void FimDeSemanaEFeriados_TemHorarioProprio()
        {
            Assert.Empty(Um("uteis", null, "08:00", "08:30", "09:00", "10:00").NaEstrada(Sabado.AddHours(9)));
            var fds = Um("fds", null, "08:00", "08:30", "09:00", "10:00");
            Assert.Single(fds.NaEstrada(Sabado.AddHours(9)));
            Assert.Single(fds.NaEstrada(new DateTime(2026, 12, 25, 9, 0, 0)));  // Natal, sexta-feira
            Assert.Single(fds.NaEstrada(new DateTime(2027, 3, 26, 9, 0, 0)));   // Sexta-feira Santa
            Assert.Empty(fds.NaEstrada(Quarta.AddHours(9)));
        }

        [Theory]
        [InlineData("A", "2026-11-18", true)]   // período escolar
        [InlineData("A", "2026-12-22", false)]  // férias do Natal
        [InlineData("D", "2026-11-18", false)]
        [InlineData("D", "2026-12-22", true)]
        [InlineData("N", "2027-08-04", false)]  // agosto
        [InlineData("N", "2027-07-07", true)]
        [InlineData("G", "2027-08-04", true)]
        [InlineData("G", "2027-07-07", false)]
        [InlineData("L", "2027-05-06", false)]  // Ascensão
        [InlineData("L", "2027-05-05", true)]
        [InlineData("K", "2028-06-13", false)]  // 13 de junho, terça-feira
        [InlineData("AL", "2027-05-06", false)]
        [InlineData("X", "2026-11-18", true)]   // só diz onde pára
        public void NotasDoHorario(string nota, string dia, bool circula) =>
            Assert.Equal(circula ? 1 : 0, Um("uteis", nota, "08:00", "08:30", "09:00", "10:00").NaEstrada(DateTime.Parse(dia).AddHours(9)).Count);

        [Fact]
        public void ProximaPartida_SaltaDiasSemAutocarros()
        {
            var h = Um("uteis", null, "08:00", "08:30", "09:00", "10:00");
            Assert.Equal(Quarta.AddHours(8), h.Proxima(Quarta.AddHours(7)).Value.Quando);
            Assert.Equal(new DateTime(2026, 11, 23, 8, 0, 0), h.Proxima(new DateTime(2026, 11, 20, 12, 0, 0)).Value.Quando); // sexta à tarde → segunda
            Assert.Null(new Horario().Proxima(Quarta));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("{")]
        [InlineData("[]")]
        [InlineData("{\"lines\":3}")]
        [InlineData("{\"lines\":[{\"number\":\"1\",\"tables\":[{\"stops\":null,\"trips\":[{\"t\":[\"x\",\"25\"]}]}]}]}")]
        public void FicheiroEstragado_NaoTemViagensNemRebenta(string json)
        {
            var h = Horario.Ler(json);
            Assert.Equal(0, h.Viagens);
            Assert.Empty(h.NaEstrada(Quarta.AddHours(9)));
        }

        [Fact]
        public void SemFicheiro_NaoTemViagens() => Assert.Equal(0, Horario.LerDe(Path.GetTempPath()).Viagens);
    }
}

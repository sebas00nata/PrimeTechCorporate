using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class PercursoTests
    {
        private static StatusInfo Estado(params (string Parte, StatusLevel Nivel)[] linhas)
        {
            var s = new StatusInfo();
            foreach (var (p, n) in linhas) s.Linhas.Add(new StatusRow { Parte = p, Nivel = n });
            return s;
        }

        [Fact]
        public void Percurso_OrdenaPorEstado()
        {
            var p = Percurso.De(Estado(("a", StatusLevel.PorFazer), ("b", StatusLevel.Feito), ("c", StatusLevel.EmCurso), ("d", StatusLevel.Feito)));
            Assert.Equal(new[] { "b", "d", "c", "a" }, p.Paragens.Select(x => x.Parte));
        }

        [Fact]
        public void Percurso_AutocarroNaUltimaEmCurso() =>
            Assert.Equal(2, Percurso.De(Estado(("a", StatusLevel.Feito), ("b", StatusLevel.EmCurso), ("c", StatusLevel.EmCurso), ("d", StatusLevel.PorFazer))).Autocarro);

        [Fact]
        public void Percurso_TudoFeito() => Assert.Equal(1, Percurso.De(Estado(("a", StatusLevel.Feito), ("b", StatusLevel.Feito))).Autocarro);

        [Fact]
        public void Percurso_TudoPorFazer() => Assert.Equal(0, Percurso.De(Estado(("a", StatusLevel.PorFazer), ("b", StatusLevel.PorFazer))).Autocarro);

        [Fact]
        public void Percurso_Vazio()
        {
            Assert.Equal(-1, Percurso.De(new StatusInfo()).Autocarro);
            Assert.Empty(Percurso.De(null).Paragens);
        }

        private static readonly string[] Barra = { "inicio", "Sites", "App", "equipa" };

        [Fact]
        public void Sentido_DescerNaBarra_EntraDeBaixo() => Assert.Equal(1, Navegacao.Sentido(Barra, "inicio", "equipa"));

        [Fact]
        public void Sentido_Subir() => Assert.Equal(-1, Navegacao.Sentido(Barra, "equipa", "Sites"));

        [Fact]
        public void Sentido_Desconhecido()
        {
            Assert.Equal(1, Navegacao.Sentido(Barra, "conta", "Sites"));
            Assert.Equal(1, Navegacao.Sentido(Barra, "Sites", "Sites"));
        }

        // ---------- Para onde volta o teclado depois de um redesenho ----------

        private static readonly (string, string)[] Quadro =
        {
            ("tarefa-1", "Gravar"), ("tarefa-1/mover+1", "Passar para Em curso"), ("tarefa-2", "Imprimir"), ("tarefa-2/mover+1", "Passar para Em curso"), ("", "Nova tarefa"),
        };

        [Fact]
        public void Foco_VoltaAoMesmoItemENaoAoPrimeiroComOMesmoNome() => Assert.Equal(3, Navegacao.Foco(Quadro, "tarefa-2/mover+1", "Passar para Em curso"));

        [Fact]
        public void Foco_BotaoQueDesapareceuFicaNoCartao() => Assert.Equal(2, Navegacao.Foco(Quadro, "tarefa-2/mover-1", "Passar para Por fazer"));

        [Fact]
        public void Foco_ItemApagadoNaoPassaParaOutro() => Assert.Equal(-1, Navegacao.Foco(Quadro, "tarefa-9/mover+1", "Passar para Em curso"));

        [Fact]
        public void Foco_SemChaveSoComNomeUnico()
        {
            Assert.Equal(4, Navegacao.Foco(Quadro, "", "Nova tarefa"));
            Assert.Equal(-1, Navegacao.Foco(Quadro, "", "Passar para Em curso"));
            Assert.Equal(-1, Navegacao.Foco(Quadro, null, ""));
        }
    }
}

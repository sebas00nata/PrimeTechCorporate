using System;
using System.Collections.Generic;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class EquipaTests
    {
        private static DateTime L(int a, int m, int d, int h = 0, int min = 0) => new DateTime(a, m, d, h, min, 0, DateTimeKind.Unspecified);

        private static EquipaEvento Ev(string titulo, DateTime inicioLisboa, TipoEvento tipo = TipoEvento.Reuniao, bool diaTodo = false, DateTime? fimLisboa = null) =>
            new EquipaEvento
            {
                Titulo = titulo,
                Tipo = tipo,
                DiaTodo = diaTodo,
                InicioUtc = Lisboa.ParaUtc(inicioLisboa),
                FimUtc = fimLisboa.HasValue ? Lisboa.ParaUtc(fimLisboa.Value) : (DateTime?)null,
            };

        [Fact]
        public void Grelha_de_dezembro_2026_comeca_segunda_30_novembro()
        {
            var g = Calendario.Grelha(2026, 12);
            Assert.Equal(42, g.Length);
            Assert.Equal(new DateTime(2026, 11, 30), g[0]);
            Assert.Equal(DayOfWeek.Monday, g[0].DayOfWeek);
            Assert.Equal(new DateTime(2027, 1, 10), g[41]);
        }

        [Fact]
        public void Grelha_de_mes_que_comeca_a_segunda_comeca_no_dia_1()
        {
            Assert.Equal(new DateTime(2027, 2, 1), Calendario.Grelha(2027, 2)[0]);
        }

        [Theory]
        [InlineData(2026, 10, 25)]
        [InlineData(2026, 3, 29)]
        public void DoDia_dia_inteiro_na_mudanca_de_hora(int a, int m, int d)
        {
            var dia = new DateTime(a, m, d);
            var ev = new[] { Ev("Entrega", L(a, m, d), TipoEvento.Entrega, diaTodo: true) };
            Assert.Single(Calendario.DoDia(ev, dia));
            Assert.Empty(Calendario.DoDia(ev, dia.AddDays(-1)));
            Assert.Empty(Calendario.DoDia(ev, dia.AddDays(1)));
        }

        [Fact]
        public void DoDia_evento_as_00h30_de_verao_fica_no_dia_certo()
        {
            var e = Ev("Cedo", L(2026, 7, 10, 0, 30));
            Assert.Equal(new DateTime(2026, 7, 9, 23, 30, 0, DateTimeKind.Utc), e.InicioUtc);
            Assert.Single(Calendario.DoDia(new[] { e }, new DateTime(2026, 7, 10)));
            Assert.Empty(Calendario.DoDia(new[] { e }, new DateTime(2026, 7, 9)));
        }

        [Fact]
        public void DoDia_evento_de_varios_dias_aparece_em_todos()
        {
            var e = Ev("Feira", L(2027, 1, 10, 9), fimLisboa: L(2027, 1, 12, 18));
            Assert.Single(Calendario.DoDia(new[] { e }, new DateTime(2027, 1, 11)));
            Assert.Single(Calendario.DoDia(new[] { e }, new DateTime(2027, 1, 12)));
            Assert.Empty(Calendario.DoDia(new[] { e }, new DateTime(2027, 1, 13)));
        }

        [Fact]
        public void DoDia_evento_que_acaba_a_meia_noite_nao_aparece_no_dia_seguinte()
        {
            var e = Ev("Jantar", L(2026, 12, 18, 23), fimLisboa: L(2026, 12, 19, 0));
            Assert.Single(Calendario.DoDia(new[] { e }, new DateTime(2026, 12, 18)));
            Assert.Empty(Calendario.DoDia(new[] { e }, new DateTime(2026, 12, 19)));
        }

        [Fact]
        public void DoDia_ordena_dia_inteiro_primeiro_depois_por_hora()
        {
            var ev = new[]
            {
                Ev("Tarde", L(2027, 1, 10, 15)),
                Ev("Manhã", L(2027, 1, 10, 9)),
                Ev("Todo o dia", L(2027, 1, 10), diaTodo: true),
            };
            Assert.Equal(new[] { "Todo o dia", "Manhã", "Tarde" }, Calendario.DoDia(ev, new DateTime(2027, 1, 10)).Select(e => e.Titulo));
        }

        [Fact]
        public void DiasParaApresentacao_conta_dias_de_Lisboa()
        {
            var ev = new[]
            {
                Ev("PAP", L(2027, 1, 20, 10), TipoEvento.Apresentacao),
                Ev("Reunião mais cedo", L(2027, 1, 18, 10)),
            };
            Assert.Equal(3, Calendario.DiasParaApresentacao(ev, Lisboa.ParaUtc(L(2027, 1, 17, 23))));
            Assert.Equal(0, Calendario.DiasParaApresentacao(ev, Lisboa.ParaUtc(L(2027, 1, 20, 18))));
            Assert.Null(Calendario.DiasParaApresentacao(ev, Lisboa.ParaUtc(L(2027, 1, 21, 8))));
            Assert.Null(Calendario.DiasParaApresentacao(new[] { Ev("Só reunião", L(2027, 1, 18)) }, Lisboa.ParaUtc(L(2027, 1, 1))));
        }

        [Fact]
        public void Proximos_ignora_passados_e_limita()
        {
            var agora = Lisboa.ParaUtc(L(2027, 1, 10, 12));
            var ev = new List<EquipaEvento>
            {
                Ev("Passado", L(2027, 1, 9, 10)),
                Ev("A decorrer", L(2027, 1, 10, 11), fimLisboa: L(2027, 1, 10, 13)),
                Ev("D", L(2027, 1, 14, 10)),
                Ev("B", L(2027, 1, 11, 10)),
                Ev("C", L(2027, 1, 12, 10)),
                Ev("Hoje inteiro", L(2027, 1, 10), diaTodo: true),
            };
            Assert.Equal(new[] { "Hoje inteiro", "A decorrer", "B" }, Calendario.Proximos(ev, agora, 3).Select(e => e.Titulo));
        }

        [Fact]
        public void AAcabar_passados_primeiro_e_ate_7_dias()
        {
            var agora = Lisboa.ParaUtc(L(2027, 1, 10, 12));
            var t = new[]
            {
                new EquipaTarefa { Titulo = "+8", Prazo = new DateTime(2027, 1, 18) },
                new EquipaTarefa { Titulo = "+3", Prazo = new DateTime(2027, 1, 13), Estado = EstadoTarefa.EmCurso },
                new EquipaTarefa { Titulo = "sem prazo" },
                new EquipaTarefa { Titulo = "ontem feita", Prazo = new DateTime(2027, 1, 9), Estado = EstadoTarefa.Feito },
                new EquipaTarefa { Titulo = "ontem", Prazo = new DateTime(2027, 1, 9) },
                new EquipaTarefa { Titulo = "+7", Prazo = new DateTime(2027, 1, 17) },
            };
            Assert.Equal(new[] { "ontem", "+3", "+7" }, Calendario.AAcabar(t, agora).Select(x => x.Titulo));
        }

        [Fact]
        public void Atrasada_so_se_o_prazo_passou_e_nao_esta_feita()
        {
            var agora = Lisboa.ParaUtc(L(2027, 1, 10, 12));
            Assert.True(Calendario.Atrasada(new EquipaTarefa { Prazo = new DateTime(2027, 1, 9) }, agora));
            Assert.False(Calendario.Atrasada(new EquipaTarefa { Prazo = new DateTime(2027, 1, 10) }, agora));
            Assert.False(Calendario.Atrasada(new EquipaTarefa { Prazo = new DateTime(2027, 1, 9), Estado = EstadoTarefa.Feito }, agora));
            Assert.False(Calendario.Atrasada(new EquipaTarefa(), agora));
        }

        [Fact]
        public void Ha_em_portugues()
        {
            var agora = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
            Assert.Equal("agora mesmo", Calendario.Ha(agora.AddSeconds(-30), agora));
            Assert.Equal("há 5 min", Calendario.Ha(agora.AddMinutes(-5), agora));
            Assert.Equal("há 2 h", Calendario.Ha(agora.AddHours(-2), agora));
            Assert.Equal("há 1 dia", Calendario.Ha(agora.AddDays(-1), agora));
            Assert.Equal("há 3 dias", Calendario.Ha(agora.AddDays(-3), agora));
            Assert.Equal("a 08/11/2026", Calendario.Ha(agora.AddDays(-40), agora));
        }

        [Theory]
        [InlineData("Sebastião Torres", "ST")]
        [InlineData("Ana", "A")]
        [InlineData("  david  maria  silva ", "DS")]
        [InlineData("", "?")]
        [InlineData(null, "?")]
        public void Iniciais_do_nome(string nome, string esperado)
        {
            Assert.Equal(esperado, new Membro { Nome = nome }.Iniciais);
        }

        [Fact]
        public void Hoje_e_a_data_de_Lisboa()
        {
            // 23:30 UTC de 30 de junho já é 1 de julho em Lisboa (hora de verão).
            Assert.Equal(new DateTime(2026, 7, 1), Lisboa.Hoje(new DateTime(2026, 6, 30, 23, 30, 0, DateTimeKind.Utc)));
        }
        [Fact]
        public void FimDiaTodo_mantem_os_dias_ao_mudar_a_data()
        {
            // A Páscoa (22/03 a 02/04, fim exclusivo a 03/04), com a mudança de hora a 28/03 pelo meio.
            var pascoa = new EquipaEvento { DiaTodo = true, InicioUtc = Lisboa.ParaUtc(new DateTime(2027, 3, 22)), FimUtc = Lisboa.ParaUtc(new DateTime(2027, 4, 3)) };
            Assert.Equal(Lisboa.ParaUtc(new DateTime(2027, 4, 3)), Calendario.FimDiaTodo(pascoa, Lisboa.ParaUtc(new DateTime(2027, 3, 22))));
            Assert.Equal(Lisboa.ParaUtc(new DateTime(2027, 4, 4)), Calendario.FimDiaTodo(pascoa, Lisboa.ParaUtc(new DateTime(2027, 3, 23))));
            // Um dia só, ou um evento com horas: sem fim.
            Assert.Null(Calendario.FimDiaTodo(new EquipaEvento { DiaTodo = true, InicioUtc = pascoa.InicioUtc }, pascoa.InicioUtc));
            Assert.Null(Calendario.FimDiaTodo(new EquipaEvento { DiaTodo = false, InicioUtc = pascoa.InicioUtc, FimUtc = pascoa.FimUtc }, pascoa.InicioUtc));
            Assert.Null(Calendario.FimDiaTodo(null, pascoa.InicioUtc));
        }
    }
}

using System;
using System.IO;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class CronogramaTests
    {
        private static readonly Guid Luis = Guid.NewGuid(), Antonio = Guid.NewGuid(), Seb = Guid.NewGuid();

        private static EquipaDados Equipa() => new EquipaDados
        {
            Membros =
            {
                new Membro { Id = Luis, Nome = "Luís Oliveira" },
                new Membro { Id = Antonio, Nome = "António Victor" },
                new Membro { Id = Seb, Nome = "Sebastiao M. Torres" },
            },
        };

        // O cronograma real, tal como vai no .exe.
        private static Cronograma Real() => Cronograma.LoadDefault();

        [Fact]
        public void FimDaSemana_e_InicioDaSemana()
        {
            Assert.Equal(new DateTime(2027, 2, 28), Cronograma.FimDaSemana(2027, 2, 4));
            Assert.Equal(new DateTime(2027, 1, 14), Cronograma.FimDaSemana(2027, 1, 2));
            Assert.Equal(new DateTime(2027, 4, 30), Cronograma.FimDaSemana(2027, 4, 4));
            Assert.Equal(new DateTime(2027, 3, 1), Cronograma.InicioDaSemana(2027, 3, 1));
            Assert.Equal(new DateTime(2027, 4, 22), Cronograma.InicioDaSemana(2027, 4, 4));
        }

        [Fact]
        public void Coincide_pelo_primeiro_e_ultimo_nome_sem_acentos()
        {
            var m = Equipa().Membros;
            Assert.Equal(Seb, Cronograma.Coincide("Sebastião Torres", m));
            Assert.Equal(Luis, Cronograma.Coincide("luis oliveira", m));
            Assert.Null(Cronograma.Coincide("David Neves", m.Concat(new[] { new Membro { Id = Guid.NewGuid(), Nome = "David" } })));
            Assert.Null(Cronograma.Coincide("Toda a equipa", m));
            Assert.Null(Cronograma.Coincide("Luís Oliveira", new[] { new Membro { Id = Guid.NewGuid(), Nome = null } }));
        }

        [Fact]
        public void Plano_cria_tarefas_com_prazo_e_responsavel()
        {
            var plano = Real().Plano(Equipa());

            var lev = plano.Tarefas.Single(t => t.Titulo == "Levantamento de requisitos");
            Assert.Equal(new DateTime(2027, 1, 7), lev.Prazo);
            Assert.Equal(Luis, lev.Responsavel);
            Assert.Equal(EstadoTarefa.PorFazer, lev.Estado);
            Assert.Contains("António Victor", lev.Notas);
            Assert.Contains("janeiro", lev.Notas);

            var maui = plano.Tarefas.Single(t => t.Titulo == "Aplicação para utilizadores (.NET MAUI)");
            Assert.Equal(new DateTime(2027, 3, 14), maui.Prazo);
            Assert.Equal(Antonio, maui.Responsavel);

            var testes = plano.Tarefas.Single(t => t.Titulo == "Testes e correção de erros");
            Assert.Null(testes.Responsavel);
            Assert.Contains("Toda a equipa", testes.Notas);

            Assert.Equal(18, plano.Tarefas.Count);
            Assert.Equal(plano.Tarefas.Count + plano.Eventos.Count, plano.Total);
        }

        [Fact]
        public void Plano_nao_repete_o_que_ja_existe()
        {
            var d = Equipa();
            d.Tarefas.Add(new EquipaTarefa { Id = 1, Titulo = "  levantamento de REQUISITOS " });
            d.Eventos.Add(new EquipaEvento { Id = 2, Titulo = "Defesa oral da PAP", InicioUtc = DateTime.UtcNow });

            var plano = Real().Plano(d);

            Assert.DoesNotContain(plano.Tarefas, t => t.Titulo == "Levantamento de requisitos");
            Assert.DoesNotContain(plano.Eventos, e => e.Titulo == "Defesa oral da PAP");
            Assert.Equal(17, plano.Tarefas.Count);
        }

        [Fact]
        public void Plano_marcos_sao_dia_inteiro_em_Lisboa()
        {
            var plano = Real().Plano(Equipa());

            var defesa = plano.Eventos.Single(e => e.Titulo == "Defesa oral da PAP");
            Assert.Equal(TipoEvento.Apresentacao, defesa.Tipo);
            Assert.True(defesa.DiaTodo);
            Assert.Equal(Lisboa.ParaUtc(new DateTime(2027, 4, 22)), defesa.InicioUtc);
            Assert.Null(defesa.FimUtc);
            Assert.Contains("confirmar", defesa.Notas);

            var pascoa = plano.Eventos.Single(e => e.Titulo.Contains("Páscoa"));
            Assert.Equal(TipoEvento.Outro, pascoa.Tipo);
            Assert.Equal(Lisboa.ParaUtc(new DateTime(2027, 3, 22)), pascoa.InicioUtc);
            // O fim é exclusivo: aparece até 2 de abril, inclusive.
            Assert.Equal(Lisboa.ParaUtc(new DateTime(2027, 4, 3)), pascoa.FimUtc);
            Assert.Single(Calendario.DoDia(plano.Eventos, new DateTime(2027, 4, 2)), e => e == pascoa);
            Assert.DoesNotContain(Calendario.DoDia(plano.Eventos, new DateTime(2027, 4, 3)), e => e == pascoa);

            Assert.Equal(5, plano.Eventos.Count);
        }

        [Fact]
        public void Parse_json_mal_escrito_da_FormatException()
        {
            Assert.Throws<FormatException>(() => Cronograma.Parse("{ não"));
            Assert.Throws<FormatException>(() => Cronograma.Parse(@"{ ""ano"": 2027, ""tarefas"": [ { ""titulo"": ""x"", ""de"": { ""mes"": 13, ""semana"": 1 }, ""ate"": { ""mes"": 1, ""semana"": 1 } } ] }"));
        }

        [Fact]
        public void LoadFrom_usa_o_ficheiro_do_repositorio_ou_o_embutido()
        {
            var tmp = Path.Combine(Path.GetTempPath(), "hub-crono-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(tmp, "hub"));
            try
            {
                Assert.Equal(18, Cronograma.LoadFrom(tmp).Tarefas.Count); // sem ficheiro: o embutido
                File.WriteAllText(Path.Combine(tmp, "hub", "cronograma.json"),
                    @"{ ""ano"": 2027, ""tarefas"": [ { ""titulo"": ""Só esta"", ""pessoas"": [""Toda a equipa""], ""de"": { ""mes"": 1, ""semana"": 1 }, ""ate"": { ""mes"": 1, ""semana"": 2 } } ] }");
                Assert.Equal("Só esta", Cronograma.LoadFrom(tmp).Tarefas.Single().Titulo);
                File.WriteAllText(Path.Combine(tmp, "hub", "cronograma.json"), "{ estragado");
                Assert.Equal(18, Cronograma.LoadFrom(tmp).Tarefas.Count);
            }
            finally { Directory.Delete(tmp, true); }
        }
        [Fact]
        public void JaImportado_quando_ha_uma_tarefa_trazida_do_cronograma()
        {
            var c = Real();
            Assert.False(c.JaImportado(new EquipaDados()));
            Assert.False(c.JaImportado(new EquipaDados { Tarefas = { new EquipaTarefa { Titulo = "Outra", Notas = "Feita à mão." } } }));
            var umaDoPlano = c.Plano(new EquipaDados()).Tarefas[0];
            Assert.True(c.JaImportado(new EquipaDados { Tarefas = { umaDoPlano } }));
            // Mesmo que mudem o título ou apaguem outras, continua dado como trazido (a faixa não volta).
            umaDoPlano.Titulo = "Título mudado";
            Assert.True(c.JaImportado(new EquipaDados { Tarefas = { umaDoPlano } }));
        }
    }
}

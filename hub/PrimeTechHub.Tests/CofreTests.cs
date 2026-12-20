using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class CofreTests : IDisposable
    {
        private readonly string _pasta = Path.Combine(Path.GetTempPath(), "hub-cofre-" + Guid.NewGuid().ToString("N"));

        public CofreTests() => Directory.CreateDirectory(_pasta);

        public void Dispose() => Directory.Delete(_pasta, true);

        private string F(string nome) => Path.Combine(_pasta, nome);

        [Fact]
        public void Guardar_e_ler_ida_e_volta_sem_texto_em_claro()
        {
            Cofre.Guardar(F("a.dat"), "refresh-secreto-123");
            Assert.Equal("refresh-secreto-123", Cofre.Ler(F("a.dat")));
            var bytes = File.ReadAllBytes(F("a.dat"));
            Assert.DoesNotContain("refresh-secreto-123", Encoding.UTF8.GetString(bytes));
            Assert.DoesNotContain("refresh-secreto-123", Encoding.Unicode.GetString(bytes));
        }

        [Fact]
        public void Guardar_cria_a_pasta()
        {
            var f = Path.Combine(_pasta, "sub", "b.dat");
            Cofre.Guardar(f, "x");
            Assert.Equal("x", Cofre.Ler(f));
        }

        [Fact]
        public void Ler_ficheiro_inexistente_e_null()
        {
            Assert.Null(Cofre.Ler(F("nao-existe.dat")));
        }

        [Fact]
        public void Ler_ficheiro_estragado_e_null()
        {
            File.WriteAllBytes(F("mau.dat"), new byte[] { 1, 2, 3, 4 });
            Assert.Null(Cofre.Ler(F("mau.dat")));
        }

        [Fact]
        public void Apagar_tira_o_ficheiro_e_nao_falha_se_nao_existir()
        {
            Cofre.Guardar(F("c.dat"), "x");
            Cofre.Apagar(F("c.dat"));
            Assert.False(File.Exists(F("c.dat")));
            Cofre.Apagar(F("c.dat"));
        }

        [Fact]
        public void SessaoGuardada_ida_e_volta_e_sem_palavra_passe()
        {
            var s = new SessaoGuardada { RefreshToken = "R9", UserId = Guid.NewGuid(), Nome = "Sebastião Torres", Email = "s@exemplo.pt" };
            s.Guardar(F("sessao.dat"));
            var l = SessaoGuardada.Ler(F("sessao.dat"));
            Assert.Equal("R9", l.RefreshToken);
            Assert.Equal(s.UserId, l.UserId);
            Assert.Equal("Sebastião Torres", l.Nome);
            Assert.Equal("s@exemplo.pt", l.Email);
            Assert.Equal(new[] { "Email", "Nome", "RefreshToken", "UserId" },
                typeof(SessaoGuardada).GetProperties().Select(p => p.Name).OrderBy(n => n));
            Assert.Null(SessaoGuardada.Ler(F("nada.dat")));
        }

        [Fact]
        public void EquipaCache_ida_e_volta()
        {
            var membro = Guid.NewGuid();
            var d = new EquipaDados
            {
                Eventos = new List<EquipaEvento>
                {
                    new EquipaEvento { Id = 3, Titulo = "PAP", Tipo = TipoEvento.Apresentacao, InicioUtc = new DateTime(2027, 1, 20, 10, 0, 0, DateTimeKind.Utc),
                        Participantes = new List<Guid> { membro }, CriadoPor = membro },
                },
                Tarefas = new List<EquipaTarefa> { new EquipaTarefa { Id = 4, Titulo = "Slides", Estado = EstadoTarefa.Feito, Prazo = new DateTime(2027, 1, 15), Responsavel = membro } },
                Avisos = new List<EquipaAviso> { new EquipaAviso { Id = 5, Texto = "Olá", CriadoPor = membro, CriadoEmUtc = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc) } },
                Membros = new List<Membro> { new Membro { Id = membro, Nome = "Carla" } },
                LidoEmUtc = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc),
            };
            EquipaCache.Guardar(F("equipa.dat"), d);
            var l = EquipaCache.Ler(F("equipa.dat"));

            var e = l.Eventos.Single();
            Assert.Equal(3, e.Id);
            Assert.Equal(DateTimeKind.Utc, e.InicioUtc.Kind);
            Assert.Equal(d.Eventos[0].InicioUtc, e.InicioUtc);
            Assert.Equal(membro, e.CriadoPor);
            Assert.Equal(new[] { membro }, e.Participantes);
            Assert.Equal(4, l.Tarefas.Single().Id);
            Assert.Equal(EstadoTarefa.Feito, l.Tarefas.Single().Estado);
            Assert.Equal("Olá", l.Avisos.Single().Texto);
            Assert.Equal(d.Avisos[0].CriadoEmUtc, l.Avisos.Single().CriadoEmUtc);
            Assert.Equal("Carla", l.Membros.Single().Nome);
            Assert.Equal(d.LidoEmUtc, l.LidoEmUtc);
            Assert.Null(EquipaCache.Ler(F("nada.dat")));
        }
    }
}

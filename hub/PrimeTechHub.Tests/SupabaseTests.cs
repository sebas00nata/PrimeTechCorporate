using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    /// <summary>Servidor a fingir: guarda os pedidos e responde pela ordem da fila.</summary>
    internal sealed class HandlerFalso : HttpMessageHandler
    {
        public readonly List<(HttpMethod Metodo, string Url, Dictionary<string, string> Cabecalhos, string Corpo)> Pedidos =
            new List<(HttpMethod, string, Dictionary<string, string>, string)>();
        private readonly Queue<Func<HttpResponseMessage>> _respostas = new Queue<Func<HttpResponseMessage>>();

        public HandlerFalso Responde(HttpStatusCode estado, string json)
        {
            _respostas.Enqueue(() => new HttpResponseMessage(estado) { Content = new StringContent(json ?? "", Encoding.UTF8, "application/json") });
            return this;
        }

        public HandlerFalso Falha()
        {
            _respostas.Enqueue(() => throw new HttpRequestException("sem rede"));
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var cab = r.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase);
            Pedidos.Add((r.Method, r.RequestUri.ToString(), cab, r.Content == null ? null : await r.Content.ReadAsStringAsync()));
            if (_respostas.Count == 0) throw new InvalidOperationException("pedido a mais: " + r.RequestUri);
            return _respostas.Dequeue()();
        }
    }

    public class SupabaseTests
    {
        private const string Url = "https://exemplo.supabase.co";
        private const string Chave = "sb_publishable_teste";
        private const string UserId = "00000000-0000-4000-b000-0000000005c1";

        private static string Token(string acesso, string refresh) =>
            "{\"access_token\":\"" + acesso + "\",\"refresh_token\":\"" + refresh + "\",\"expires_in\":3600," +
            "\"user\":{\"id\":\"" + UserId + "\",\"email\":\"ceo@exemplo.pt\"}}";

        private static SupabaseCliente ComSessao(HandlerFalso h) =>
            new SupabaseCliente(Url, Chave, h) { Sessao = new Sessao { AccessToken = "A1", RefreshToken = "R1", UserId = new Guid(UserId) } };

        [Fact]
        public async Task Entrar_manda_email_e_chave()
        {
            var h = new HandlerFalso().Responde(HttpStatusCode.OK, Token("A1", "R1"));
            var c = new SupabaseCliente(Url, Chave, h);
            Sessao avisada = null;
            c.SessaoMudou += s => avisada = s;

            var s1 = await c.EntrarAsync("ceo@exemplo.pt", "segredo");

            var p = h.Pedidos.Single();
            Assert.Equal(HttpMethod.Post, p.Metodo);
            Assert.Equal(Url + "/auth/v1/token?grant_type=password", p.Url);
            Assert.Equal(Chave, p.Cabecalhos["apikey"]);
            Assert.Contains("\"email\":\"ceo@exemplo.pt\"", p.Corpo);
            Assert.Contains("\"password\":\"segredo\"", p.Corpo);
            Assert.Equal("A1", s1.AccessToken);
            Assert.Equal("R1", s1.RefreshToken);
            Assert.Equal(new Guid(UserId), s1.UserId);
            Assert.Equal("ceo@exemplo.pt", s1.Email);
            Assert.True(s1.ExpiraEmUtc > DateTime.UtcNow.AddMinutes(50));
            Assert.Same(s1, avisada);
            Assert.Same(s1, c.Sessao);
        }

        [Theory]
        [InlineData("{\"code\":400,\"error_code\":\"invalid_credentials\",\"msg\":\"Invalid login credentials\"}")]
        [InlineData("{\"error\":\"invalid_grant\",\"error_description\":\"Invalid login credentials\"}")]
        public async Task Entrar_credenciais_erradas(string resposta)
        {
            var c = new SupabaseCliente(Url, Chave, new HandlerFalso().Responde(HttpStatusCode.BadRequest, resposta));
            var e = await Assert.ThrowsAsync<SupabaseErro>(() => c.EntrarAsync("a@b.pt", "x"));
            Assert.Equal(ErroTipo.Credenciais, e.Tipo);
            Assert.Null(c.Sessao);
        }

        [Fact]
        public async Task Entrar_email_por_confirmar()
        {
            var c = new SupabaseCliente(Url, Chave, new HandlerFalso().Responde(HttpStatusCode.BadRequest, "{\"error_code\":\"email_not_confirmed\"}"));
            Assert.Equal(ErroTipo.EmailPorConfirmar, (await Assert.ThrowsAsync<SupabaseErro>(() => c.EntrarAsync("a@b.pt", "x"))).Tipo);
        }

        [Fact]
        public async Task Sem_internet_e_servidor_em_baixo()
        {
            var c1 = new SupabaseCliente(Url, Chave, new HandlerFalso().Falha());
            Assert.Equal(ErroTipo.SemInternet, (await Assert.ThrowsAsync<SupabaseErro>(() => c1.EntrarAsync("a@b.pt", "x"))).Tipo);
            var c2 = new SupabaseCliente(Url, Chave, new HandlerFalso().Responde(HttpStatusCode.ServiceUnavailable, ""));
            Assert.Equal(ErroTipo.Servidor, (await Assert.ThrowsAsync<SupabaseErro>(() => c2.EntrarAsync("a@b.pt", "x"))).Tipo);
        }

        [Fact]
        public async Task Pedido_com_401_renova_uma_vez_e_repete()
        {
            var h = new HandlerFalso()
                .Responde(HttpStatusCode.Unauthorized, "{\"message\":\"JWT expired\"}")
                .Responde(HttpStatusCode.OK, Token("A2", "R2"))
                .Responde(HttpStatusCode.OK, "[]");
            var c = ComSessao(h);
            Sessao avisada = null;
            c.SessaoMudou += s => avisada = s;

            var r = await c.PedidoAsync(HttpMethod.Get, "/rest/v1/equipa_avisos");

            Assert.Equal("[]", r);
            Assert.Equal(3, h.Pedidos.Count);
            Assert.Equal("Bearer A1", h.Pedidos[0].Cabecalhos["Authorization"]);
            Assert.Equal(Url + "/auth/v1/token?grant_type=refresh_token", h.Pedidos[1].Url);
            Assert.Contains("\"refresh_token\":\"R1\"", h.Pedidos[1].Corpo);
            Assert.Equal("Bearer A2", h.Pedidos[2].Cabecalhos["Authorization"]);
            Assert.Equal(Chave, h.Pedidos[2].Cabecalhos["apikey"]);
            Assert.Equal("R2", avisada.RefreshToken);
        }

        [Fact]
        public async Task Renovacao_recusada_sai_da_conta()
        {
            var h = new HandlerFalso()
                .Responde(HttpStatusCode.Unauthorized, "{}")
                .Responde(HttpStatusCode.BadRequest, "{\"error_code\":\"refresh_token_already_used\"}");
            var c = ComSessao(h);
            bool saiu = false;
            c.SessaoMudou += s => saiu = s == null;

            var e = await Assert.ThrowsAsync<SupabaseErro>(() => c.PedidoAsync(HttpMethod.Get, "/rest/v1/equipa_avisos"));

            Assert.Equal(ErroTipo.SessaoRecusada, e.Tipo);
            Assert.Null(c.Sessao);
            Assert.True(saiu);
        }

        [Theory]
        [InlineData(429)]
        [InlineData(408)]
        [InlineData(404)]
        public async Task Renovacao_com_erro_passageiro_mantem_a_sessao(int estado)
        {
            var h = new HandlerFalso()
                .Responde(HttpStatusCode.Unauthorized, "{}")
                .Responde((HttpStatusCode)estado, "{\"message\":\"too many requests\"}");
            var c = ComSessao(h);

            var e = await Assert.ThrowsAsync<SupabaseErro>(() => c.PedidoAsync(HttpMethod.Get, "/rest/v1/equipa_avisos"));

            Assert.Equal(ErroTipo.Servidor, e.Tipo);
            Assert.NotNull(c.Sessao);
        }

        [Fact]
        public async Task Renovar_sem_internet_mantem_a_sessao()
        {
            var c = ComSessao(new HandlerFalso().Falha());
            Assert.Equal(ErroTipo.SemInternet, (await Assert.ThrowsAsync<SupabaseErro>(() => c.RenovarAsync())).Tipo);
            Assert.NotNull(c.Sessao);
        }

        [Fact]
        public async Task Sair_avisa_o_servidor_e_apaga_a_sessao()
        {
            var h = new HandlerFalso().Responde(HttpStatusCode.NoContent, "");
            var c = ComSessao(h);
            bool saiu = false;
            c.SessaoMudou += s => saiu = s == null;
            await c.SairAsync();
            // Só esta sessão: sem scope=local, o servidor terminava também a sessão no site e na app.
            Assert.Equal(Url + "/auth/v1/logout?scope=local", h.Pedidos.Single().Url);
            Assert.Equal("Bearer A1", h.Pedidos.Single().Cabecalhos["Authorization"]);
            Assert.Null(c.Sessao);
            Assert.True(saiu);
        }

        [Fact]
        public async Task Sair_sem_internet_apaga_na_mesma()
        {
            var c = ComSessao(new HandlerFalso().Falha());
            await c.SairAsync();
            Assert.Null(c.Sessao);
        }

        [Fact]
        public async Task EhCeo_le_rpc()
        {
            var h = new HandlerFalso().Responde(HttpStatusCode.OK, "true");
            Assert.True(await new EquipaApi(ComSessao(h)).EhCeoAsync());
            Assert.Equal(HttpMethod.Post, h.Pedidos[0].Metodo);
            Assert.Equal(Url + "/rest/v1/rpc/e_ceo", h.Pedidos[0].Url);
            Assert.False(await new EquipaApi(ComSessao(new HandlerFalso().Responde(HttpStatusCode.OK, "false"))).EhCeoAsync());
        }

        [Fact]
        public async Task MeuNome_le_meu_perfil()
        {
            var h = new HandlerFalso().Responde(HttpStatusCode.OK, "[{\"nome\":\"Sebastião Torres\",\"plano\":\"gratuito\",\"cargo\":\"CEO\"}]");
            Assert.Equal("Sebastião Torres", await new EquipaApi(ComSessao(h)).MeuNomeAsync());
            Assert.Equal(Url + "/rest/v1/rpc/meu_perfil", h.Pedidos[0].Url);
        }

        [Fact]
        public async Task GuardarEvento_novo_faz_post_e_existente_faz_patch()
        {
            const string linha = "[{\"id\":7,\"titulo\":\"Reunião\",\"tipo\":\"reuniao\",\"inicio\":\"2027-01-10T10:00:00+00:00\",\"fim\":null," +
                                 "\"dia_todo\":false,\"local\":null,\"notas\":null,\"participantes\":[],\"criado_por\":\"" + UserId + "\"}]";
            var h = new HandlerFalso().Responde(HttpStatusCode.Created, linha).Responde(HttpStatusCode.OK, linha);
            var api = new EquipaApi(ComSessao(h));
            var ev = new EquipaEvento { Titulo = "Reunião", Tipo = TipoEvento.Reuniao, InicioUtc = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc) };

            var criado = await api.GuardarEventoAsync(ev);
            Assert.Equal(7, criado.Id);
            Assert.Equal(HttpMethod.Post, h.Pedidos[0].Metodo);
            Assert.Equal(Url + "/rest/v1/equipa_eventos", h.Pedidos[0].Url);
            Assert.Equal("return=representation", h.Pedidos[0].Cabecalhos["Prefer"]);
            Assert.DoesNotContain("\"id\"", h.Pedidos[0].Corpo);
            Assert.DoesNotContain("criado_por", h.Pedidos[0].Corpo);

            await api.GuardarEventoAsync(criado);
            Assert.Equal(new HttpMethod("PATCH"), h.Pedidos[1].Metodo);
            Assert.Equal(Url + "/rest/v1/equipa_eventos?id=eq.7", h.Pedidos[1].Url);
        }

        [Fact]
        public async Task Patch_sem_linhas_e_ja_apagado()
        {
            var api = new EquipaApi(ComSessao(new HandlerFalso().Responde(HttpStatusCode.OK, "[]")));
            var e = await Assert.ThrowsAsync<SupabaseErro>(() => api.GuardarTarefaAsync(new EquipaTarefa { Id = 3, Titulo = "x" }));
            Assert.Equal(ErroTipo.JaApagado, e.Tipo);
        }

        [Fact]
        public async Task Apagar_e_publicar()
        {
            var h = new HandlerFalso()
                .Responde(HttpStatusCode.NoContent, "")
                .Responde(HttpStatusCode.Created, "[{\"id\":4,\"texto\":\"Olá\",\"criado_por\":\"" + UserId + "\",\"criado_em\":\"2026-12-18T09:00:00.123456+00:00\"}]");
            var api = new EquipaApi(ComSessao(h));
            await api.ApagarEventoAsync(9);
            Assert.Equal(HttpMethod.Delete, h.Pedidos[0].Metodo);
            Assert.Equal(Url + "/rest/v1/equipa_eventos?id=eq.9", h.Pedidos[0].Url);

            var aviso = await api.PublicarAvisoAsync("Olá");
            Assert.Equal(Url + "/rest/v1/equipa_avisos", h.Pedidos[1].Url);
            Assert.Equal("{\"texto\":\"Olá\"}", h.Pedidos[1].Corpo);
            Assert.Equal(4, aviso.Id);
            Assert.Equal(new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc), aviso.CriadoEmUtc.AddTicks(-(aviso.CriadoEmUtc.Ticks % TimeSpan.TicksPerSecond)));
        }

        [Fact]
        public void Json_do_evento_ida_e_volta()
        {
            var d = (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(
                "{\"id\":5,\"titulo\":\"PAP\",\"tipo\":\"apresentacao\",\"inicio\":\"2027-01-20T10:00:00+00:00\",\"fim\":\"2027-01-20T11:30:00+00:00\"," +
                "\"dia_todo\":false,\"local\":\"Escola\",\"notas\":\"Levar portátil\",\"participantes\":[\"" + UserId + "\"],\"criado_por\":null}");
            var e = EquipaJson.Evento(d);
            Assert.Equal(5, e.Id);
            Assert.Equal(TipoEvento.Apresentacao, e.Tipo);
            Assert.Equal(new DateTime(2027, 1, 20, 10, 0, 0, DateTimeKind.Utc), e.InicioUtc);
            Assert.Equal(DateTimeKind.Utc, e.InicioUtc.Kind);
            Assert.Equal(new DateTime(2027, 1, 20, 11, 30, 0, DateTimeKind.Utc), e.FimUtc);
            Assert.Equal("Escola", e.Local);
            Assert.Equal(new[] { new Guid(UserId) }, e.Participantes);
            Assert.Null(e.CriadoPor);

            var l = EquipaJson.Linha(e);
            Assert.Equal("apresentacao", l["tipo"]);
            Assert.Equal("2027-01-20T10:00:00.0000000Z", l["inicio"]);
            Assert.False(l.ContainsKey("id"));
            Assert.False(l.ContainsKey("criado_por"));
        }

        [Fact]
        public void Json_da_tarefa_com_prazo_e_estado()
        {
            var d = (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(
                "{\"id\":2,\"titulo\":\"Slides\",\"estado\":\"em_curso\",\"responsavel\":\"" + UserId + "\",\"prazo\":\"2027-01-15\",\"notas\":null}");
            var t = EquipaJson.Tarefa(d);
            Assert.Equal(EstadoTarefa.EmCurso, t.Estado);
            Assert.Equal(new DateTime(2027, 1, 15), t.Prazo);
            Assert.Equal(new Guid(UserId), t.Responsavel);
            var l = EquipaJson.Linha(t);
            Assert.Equal("em_curso", l["estado"]);
            Assert.Equal("2027-01-15", l["prazo"]);
        }

        [Fact]
        public async Task LerTudo_pede_as_quatro_coisas()
        {
            var h = new HandlerFalso()
                .Responde(HttpStatusCode.OK, "[]")
                .Responde(HttpStatusCode.OK, "[]")
                .Responde(HttpStatusCode.OK, "[]")
                .Responde(HttpStatusCode.OK, "[{\"id\":\"" + UserId + "\",\"nome\":\"Carla\"}]");
            var dados = await new EquipaApi(ComSessao(h)).LerTudoAsync();
            Assert.Equal(Url + "/rest/v1/equipa_eventos?select=*&order=inicio.asc", h.Pedidos[0].Url);
            Assert.Equal(Url + "/rest/v1/equipa_tarefas?select=*&order=prazo.asc.nullslast,id.asc", h.Pedidos[1].Url);
            Assert.Equal(Url + "/rest/v1/equipa_avisos?select=*&order=criado_em.desc&limit=50", h.Pedidos[2].Url);
            Assert.Equal(Url + "/rest/v1/rpc/equipa_membros", h.Pedidos[3].Url);
            Assert.Equal("Carla", dados.Membros.Single().Nome);
            Assert.True(dados.LidoEmUtc > DateTime.UtcNow.AddMinutes(-1));
        }
    }
}

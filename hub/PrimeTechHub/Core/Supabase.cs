using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    /// <summary>A sessão de uma conta do BussTrack (a mesma do site e da app).</summary>
    public sealed class Sessao
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTime ExpiraEmUtc { get; set; }
        public Guid UserId { get; set; }
        public string Email { get; set; }
    }

    public enum ErroTipo { Credenciais, EmailPorConfirmar, SemInternet, Servidor, SemPermissao, SessaoRecusada, JaApagado, Invalido }

    /// <summary>Um erro do servidor, já com uma frase simples para mostrar.</summary>
    public sealed class SupabaseErro : Exception
    {
        public ErroTipo Tipo { get; }

        public SupabaseErro(ErroTipo tipo, string detalhe = null) : base(Texto(tipo)) { Tipo = tipo; Detalhe = detalhe; }

        public string Detalhe { get; }

        public static string Texto(ErroTipo t)
        {
            switch (t)
            {
                case ErroTipo.Credenciais: return "O email ou a palavra-passe não estão certos.";
                case ErroTipo.EmailPorConfirmar: return "Esta conta ainda não foi confirmada. Abre o email de confirmação que o BussTrack te enviou.";
                case ErroTipo.SemInternet: return "Sem ligação à internet (ou o servidor não responde).";
                case ErroTipo.Servidor: return "O servidor está a acordar ou com problemas. Tenta daqui a um minuto.";
                case ErroTipo.SemPermissao: return "Esta conta não tem acesso à área da equipa (é só para contas CEO).";
                case ErroTipo.SessaoRecusada: return "A sessão terminou. Entra outra vez com a tua conta.";
                case ErroTipo.JaApagado: return "Isto já foi apagado por outra pessoa.";
                default: return "O servidor não aceitou estes dados (algum texto é demasiado comprido?).";
            }
        }
    }

    /// <summary>
    /// Fala com o Supabase do BussTrack: entrar (Auth) e pedidos às tabelas (REST) com a sessão.
    /// Só usa a chave pública (publishable); quem pode ver o quê decide-o o servidor (RLS).
    /// </summary>
    public sealed class SupabaseCliente
    {
        private readonly string _url;
        private readonly string _chave;
        private readonly HttpClient _http;
        private readonly SemaphoreSlim _renovar = new SemaphoreSlim(1, 1);
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public SupabaseCliente(string url, string chave, HttpMessageHandler handler = null)
        {
            _url = url.TrimEnd('/');
            _chave = chave;
            _http = handler == null ? new HttpClient() : new HttpClient(handler, false);
            _http.Timeout = TimeSpan.FromSeconds(15);
        }

        public Sessao Sessao { get; set; }

        /// <summary>A sessão mudou (entrou ou renovou); null = saiu ou foi recusada. Serve para a guardar.</summary>
        public event Action<Sessao> SessaoMudou;

        public async Task<Sessao> EntrarAsync(string email, string palavraPasse)
        {
            var corpo = Json.Serialize(new Dictionary<string, object> { ["email"] = email, ["password"] = palavraPasse });
            var (estado, texto) = await EnviarAsync(HttpMethod.Post, "/auth/v1/token?grant_type=password", corpo, null, false);
            if (estado != HttpStatusCode.OK) throw ErroAuth(estado, texto, false);
            return Definir(LerSessao(texto));
        }

        /// <summary>Troca o refresh token por uma sessão nova. Recusado → sai da conta.</summary>
        public async Task RenovarAsync()
        {
            var atual = Sessao ?? throw new SupabaseErro(ErroTipo.SessaoRecusada);
            var corpo = Json.Serialize(new Dictionary<string, object> { ["refresh_token"] = atual.RefreshToken });
            var (estado, texto) = await EnviarAsync(HttpMethod.Post, "/auth/v1/token?grant_type=refresh_token", corpo, null, false);
            if (estado == HttpStatusCode.OK) { Definir(LerSessao(texto)); return; }
            var erro = ErroAuth(estado, texto, true);
            if (erro.Tipo == ErroTipo.SessaoRecusada) Limpar();
            throw erro;
        }

        public async Task SairAsync()
        {
            var atual = Sessao;
            if (atual != null)
            {
                try { await EnviarAsync(HttpMethod.Post, "/auth/v1/logout?scope=local", "{}", atual.AccessToken, false); }
                catch (SupabaseErro) { /* sem internet: a sessão apaga-se na mesma neste PC */ }
            }
            Limpar();
        }

        /// <summary>
        /// Pedido com a sessão. Com 401 (sessão expirada) renova uma vez e repete.
        /// <paramref name="representacao"/> pede ao servidor que devolva as linhas criadas ou mudadas.
        /// </summary>
        public async Task<string> PedidoAsync(HttpMethod metodo, string caminho, string corpoJson = null, bool representacao = false)
        {
            var atual = Sessao ?? throw new SupabaseErro(ErroTipo.SessaoRecusada);
            var (estado, texto) = await EnviarAsync(metodo, caminho, corpoJson, atual.AccessToken, representacao);
            if (estado == HttpStatusCode.Unauthorized)
            {
                await _renovar.WaitAsync();
                try
                {
                    // Outro pedido pode já ter renovado enquanto este esperava.
                    if (Sessao != null && Sessao.AccessToken == atual.AccessToken) await RenovarAsync();
                }
                finally { _renovar.Release(); }
                if (Sessao == null) throw new SupabaseErro(ErroTipo.SessaoRecusada);
                (estado, texto) = await EnviarAsync(metodo, caminho, corpoJson, Sessao.AccessToken, representacao);
                if (estado == HttpStatusCode.Unauthorized) { Limpar(); throw new SupabaseErro(ErroTipo.SessaoRecusada, texto); }
            }
            if ((int)estado >= 200 && (int)estado < 300) return texto;
            if (estado == HttpStatusCode.Forbidden) throw new SupabaseErro(ErroTipo.SemPermissao, texto);
            if ((int)estado >= 500) throw new SupabaseErro(ErroTipo.Servidor, texto);
            throw new SupabaseErro(ErroTipo.Invalido, texto);
        }

        private async Task<(HttpStatusCode, string)> EnviarAsync(HttpMethod metodo, string caminho, string corpo, string token, bool representacao)
        {
            using (var pedido = new HttpRequestMessage(metodo, _url + caminho))
            {
                pedido.Headers.TryAddWithoutValidation("apikey", _chave);
                if (token != null) pedido.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
                if (representacao) pedido.Headers.TryAddWithoutValidation("Prefer", "return=representation");
                if (corpo != null) pedido.Content = new StringContent(corpo, Encoding.UTF8, "application/json");
                try
                {
                    using (var r = await _http.SendAsync(pedido).ConfigureAwait(false))
                    {
                        var texto = r.Content == null ? "" : await r.Content.ReadAsStringAsync().ConfigureAwait(false);
                        return (r.StatusCode, texto);
                    }
                }
                catch (HttpRequestException) { throw new SupabaseErro(ErroTipo.SemInternet); }
                catch (TaskCanceledException) { throw new SupabaseErro(ErroTipo.SemInternet); } // tempo limite
            }
        }

        private static SupabaseErro ErroAuth(HttpStatusCode estado, string texto, bool renovar)
        {
            if ((int)estado >= 500) return new SupabaseErro(ErroTipo.Servidor, texto);
            string codigo = null;
            try
            {
                if (Json.DeserializeObject(texto ?? "") is Dictionary<string, object> d)
                    codigo = (d.TryGetValue("error_code", out var c) ? c : d.TryGetValue("error", out var e) ? e : null) as string;
            }
            catch (ArgumentException) { }
            // Na renovação, só 400/401/403 querem dizer "sessão recusada"; 429, 404 de um proxy, etc. são passageiros.
            if (renovar)
                return estado == HttpStatusCode.BadRequest || estado == HttpStatusCode.Unauthorized || estado == HttpStatusCode.Forbidden
                    ? new SupabaseErro(ErroTipo.SessaoRecusada, texto)
                    : new SupabaseErro(ErroTipo.Servidor, texto);
            if (codigo == "email_not_confirmed") return new SupabaseErro(ErroTipo.EmailPorConfirmar, texto);
            if (codigo == "invalid_credentials" || codigo == "invalid_grant" || estado == HttpStatusCode.BadRequest)
                return new SupabaseErro(ErroTipo.Credenciais, texto);
            return new SupabaseErro(ErroTipo.Servidor, texto);
        }

        private static Sessao LerSessao(string texto)
        {
            var d = (Dictionary<string, object>)Json.DeserializeObject(texto);
            var user = d.TryGetValue("user", out var u) ? u as Dictionary<string, object> : null;
            int segundos = d.TryGetValue("expires_in", out var ex) ? Convert.ToInt32(ex) : 3600;
            return new Sessao
            {
                AccessToken = (string)d["access_token"],
                RefreshToken = (string)d["refresh_token"],
                ExpiraEmUtc = DateTime.UtcNow.AddSeconds(segundos),
                UserId = user != null && user.TryGetValue("id", out var id) ? new Guid((string)id) : Guid.Empty,
                Email = user != null && user.TryGetValue("email", out var em) ? em as string : null,
            };
        }

        private Sessao Definir(Sessao s)
        {
            Sessao = s;
            SessaoMudou?.Invoke(s);
            return s;
        }

        private void Limpar()
        {
            Sessao = null;
            SessaoMudou?.Invoke(null);
        }
    }
}

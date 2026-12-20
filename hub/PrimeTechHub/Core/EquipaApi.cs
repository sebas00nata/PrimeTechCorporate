using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    /// <summary>Ler e mudar o calendário, as tarefas e os avisos da equipa (tabelas do 005_equipa.sql).</summary>
    public sealed class EquipaApi
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private static readonly HttpMethod Patch = new HttpMethod("PATCH");
        private readonly SupabaseCliente _c;

        public EquipaApi(SupabaseCliente cliente) => _c = cliente;

        public SupabaseCliente Cliente => _c;

        public async Task<bool> EhCeoAsync() =>
            (await _c.PedidoAsync(HttpMethod.Post, "/rest/v1/rpc/e_ceo", "{}")).Trim() == "true";

        public async Task<string> MeuNomeAsync()
        {
            var linhas = Linhas(await _c.PedidoAsync(HttpMethod.Post, "/rest/v1/rpc/meu_perfil", "{}"));
            return linhas.Count > 0 ? EquipaJson.Texto(linhas[0], "nome") : null;
        }

        public async Task<EquipaDados> LerTudoAsync()
        {
            var eventos = Linhas(await _c.PedidoAsync(HttpMethod.Get, "/rest/v1/equipa_eventos?select=*&order=inicio.asc"));
            var tarefas = Linhas(await _c.PedidoAsync(HttpMethod.Get, "/rest/v1/equipa_tarefas?select=*&order=prazo.asc.nullslast,id.asc"));
            var avisos = Linhas(await _c.PedidoAsync(HttpMethod.Get, "/rest/v1/equipa_avisos?select=*&order=criado_em.desc&limit=50"));
            var membros = Linhas(await _c.PedidoAsync(HttpMethod.Post, "/rest/v1/rpc/equipa_membros", "{}"));
            return new EquipaDados
            {
                Eventos = eventos.Select(EquipaJson.Evento).ToList(),
                Tarefas = tarefas.Select(EquipaJson.Tarefa).ToList(),
                Avisos = avisos.Select(EquipaJson.Aviso).ToList(),
                Membros = membros.Select(EquipaJson.Membro).ToList(),
                LidoEmUtc = DateTime.UtcNow,
            };
        }

        public async Task<EquipaEvento> GuardarEventoAsync(EquipaEvento e) =>
            EquipaJson.Evento(await GuardarAsync("equipa_eventos", e.Id, EquipaJson.Linha(e)));

        public Task ApagarEventoAsync(long id) => _c.PedidoAsync(HttpMethod.Delete, "/rest/v1/equipa_eventos?id=eq." + id);

        public async Task<EquipaTarefa> GuardarTarefaAsync(EquipaTarefa t) =>
            EquipaJson.Tarefa(await GuardarAsync("equipa_tarefas", t.Id, EquipaJson.Linha(t)));

        public Task ApagarTarefaAsync(long id) => _c.PedidoAsync(HttpMethod.Delete, "/rest/v1/equipa_tarefas?id=eq." + id);

        public async Task<EquipaAviso> PublicarAvisoAsync(string texto) =>
            EquipaJson.Aviso(await GuardarAsync("equipa_avisos", 0, new Dictionary<string, object> { ["texto"] = texto }));

        public Task ApagarAvisoAsync(long id) => _c.PedidoAsync(HttpMethod.Delete, "/rest/v1/equipa_avisos?id=eq." + id);

        /// <summary>Id 0 cria; senão muda. Sem linha devolvida = outra pessoa apagou entretanto.</summary>
        private async Task<Dictionary<string, object>> GuardarAsync(string tabela, long id, Dictionary<string, object> linha)
        {
            var corpo = Json.Serialize(linha);
            var texto = id == 0
                ? await _c.PedidoAsync(HttpMethod.Post, "/rest/v1/" + tabela, corpo, true)
                : await _c.PedidoAsync(Patch, "/rest/v1/" + tabela + "?id=eq." + id, corpo, true);
            var linhas = Linhas(texto);
            if (linhas.Count == 0) throw new SupabaseErro(ErroTipo.JaApagado);
            return linhas[0];
        }

        private static List<Dictionary<string, object>> Linhas(string texto)
        {
            var o = string.IsNullOrWhiteSpace(texto) ? null : Json.DeserializeObject(texto);
            if (o is object[] a) return a.OfType<Dictionary<string, object>>().ToList();
            if (o is Dictionary<string, object> d) return new List<Dictionary<string, object>> { d };
            return new List<Dictionary<string, object>>();
        }
    }

    /// <summary>Linhas das tabelas (JSON do Supabase) ↔ objetos do Hub.</summary>
    public static class EquipaJson
    {
        private static readonly string[] Tipos = { "reuniao", "entrega", "apresentacao", "outro" };
        private static readonly string[] Estados = { "por_fazer", "em_curso", "feito" };

        public static EquipaEvento Evento(Dictionary<string, object> d) => new EquipaEvento
        {
            Id = Long(d, "id"),
            Titulo = Texto(d, "titulo"),
            Tipo = (TipoEvento)Math.Max(0, Array.IndexOf(Tipos, Texto(d, "tipo"))),
            InicioUtc = Hora(d, "inicio") ?? DateTime.MinValue,
            FimUtc = Hora(d, "fim"),
            DiaTodo = d.TryGetValue("dia_todo", out var dt) && dt is bool b && b,
            Local = Texto(d, "local"),
            Notas = Texto(d, "notas"),
            Participantes = d.TryGetValue("participantes", out var p) && p is object[] lista
                ? lista.OfType<string>().Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToList()
                : new List<Guid>(),
            CriadoPor = Id(d, "criado_por"),
        };

        public static EquipaTarefa Tarefa(Dictionary<string, object> d) => new EquipaTarefa
        {
            Id = Long(d, "id"),
            Titulo = Texto(d, "titulo"),
            Estado = (EstadoTarefa)Math.Max(0, Array.IndexOf(Estados, Texto(d, "estado"))),
            Responsavel = Id(d, "responsavel"),
            Prazo = DateTime.TryParseExact(Texto(d, "prazo") ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var pr)
                ? pr : (DateTime?)null,
            Notas = Texto(d, "notas"),
        };

        public static EquipaAviso Aviso(Dictionary<string, object> d) => new EquipaAviso
        {
            Id = Long(d, "id"),
            Texto = Texto(d, "texto"),
            CriadoPor = Id(d, "criado_por"),
            CriadoEmUtc = Hora(d, "criado_em") ?? DateTime.UtcNow,
        };

        public static Membro Membro(Dictionary<string, object> d) => new Membro { Id = Id(d, "id") ?? Guid.Empty, Nome = Texto(d, "nome") };

        /// <summary>O que se manda ao criar ou mudar. Sem <c>id</c> nem <c>criado_por</c> (o servidor põe-nos).</summary>
        public static Dictionary<string, object> Linha(EquipaEvento e) => new Dictionary<string, object>
        {
            ["titulo"] = e.Titulo,
            ["tipo"] = Tipos[(int)e.Tipo],
            ["inicio"] = Iso(e.InicioUtc),
            ["fim"] = e.FimUtc.HasValue ? Iso(e.FimUtc.Value) : null,
            ["dia_todo"] = e.DiaTodo,
            ["local"] = Vazio(e.Local),
            ["notas"] = Vazio(e.Notas),
            ["participantes"] = (e.Participantes ?? new List<Guid>()).Select(g => g.ToString()).ToArray(),
        };

        public static Dictionary<string, object> Linha(EquipaTarefa t) => new Dictionary<string, object>
        {
            ["titulo"] = t.Titulo,
            ["estado"] = Estados[(int)t.Estado],
            ["responsavel"] = t.Responsavel?.ToString(),
            ["prazo"] = t.Prazo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["notas"] = Vazio(t.Notas),
        };

        private static string Iso(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture);

        private static string Vazio(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        public static string Texto(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) ? v as string : null;

        private static long Long(Dictionary<string, object> d, string k) =>
            d.TryGetValue(k, out var v) && v != null ? Convert.ToInt64(v, CultureInfo.InvariantCulture) : 0;

        private static Guid? Id(Dictionary<string, object> d, string k) => Guid.TryParse(Texto(d, k) ?? "", out var g) ? g : (Guid?)null;

        private static DateTime? Hora(Dictionary<string, object> d, string k)
        {
            var s = Texto(d, k);
            if (s == null) return null;
            return DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var o)
                ? o.UtcDateTime : (DateTime?)null;
        }
    }
}

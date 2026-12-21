using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    /// <summary>
    /// Ficheiros cifrados com a proteção do Windows (DPAPI): só a mesma conta do Windows, neste PC, os lê.
    /// Guarda a sessão (nunca a palavra-passe) e a última cópia da área da equipa.
    /// </summary>
    public static class Cofre
    {
        private static readonly byte[] Entropia = Encoding.UTF8.GetBytes("PrimeTechHub");

        // Os testes automáticos (PRIMETECH_HUB_SEGUNDO_PLANO=1) usam uma pasta à parte: nunca leem, gravam
        // nem apagam a sessão verdadeira de quem está a usar o Hub neste PC.
        private static string Pasta => Environment.GetEnvironmentVariable("PRIMETECH_HUB_SEGUNDO_PLANO") == "1"
            ? Path.Combine(Path.GetTempPath(), "PrimeTech Hub (testes)")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrimeTech Hub");

        public static string SessaoPath => Path.Combine(Pasta, "sessao.dat");

        public static string EquipaPath => Path.Combine(Pasta, "equipa.dat");

        public static void Guardar(string path, string texto)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var cifrado = ProtectedData.Protect(Encoding.UTF8.GetBytes(texto ?? ""), Entropia, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(path, cifrado);
        }

        /// <summary>O texto guardado, ou null se o ficheiro não existir ou não se conseguir decifrar.</summary>
        public static string Ler(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), Entropia, DataProtectionScope.CurrentUser));
            }
            catch (CryptographicException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public static void Apagar(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>O que fica guardado da sessão: o refresh token e quem é. Sem palavra-passe.</summary>
    public sealed class SessaoGuardada
    {
        public string RefreshToken { get; set; }
        public Guid UserId { get; set; }
        public string Nome { get; set; }
        public string Email { get; set; }

        public void Guardar(string path) => Cofre.Guardar(path, new JavaScriptSerializer().Serialize(new Dictionary<string, object>
        {
            ["refresh_token"] = RefreshToken,
            ["user_id"] = UserId.ToString(),
            ["nome"] = Nome,
            ["email"] = Email,
        }));

        public static SessaoGuardada Ler(string path)
        {
            var texto = Cofre.Ler(path);
            if (texto == null) return null;
            try
            {
                if (!(new JavaScriptSerializer().DeserializeObject(texto) is Dictionary<string, object> d)) return null;
                var refresh = EquipaJson.Texto(d, "refresh_token");
                if (string.IsNullOrEmpty(refresh)) return null;
                return new SessaoGuardada
                {
                    RefreshToken = refresh,
                    UserId = Guid.TryParse(EquipaJson.Texto(d, "user_id") ?? "", out var g) ? g : Guid.Empty,
                    Nome = EquipaJson.Texto(d, "nome"),
                    Email = EquipaJson.Texto(d, "email"),
                };
            }
            catch (ArgumentException) { return null; }
        }
    }

    /// <summary>A última leitura boa da área da equipa, para ver sem internet.</summary>
    public static class EquipaCache
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        private static string Iso(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture);

        public static void Guardar(string path, EquipaDados d)
        {
            var eventos = d.Eventos.Select(e =>
            {
                var l = EquipaJson.Linha(e);
                l["id"] = e.Id;
                l["criado_por"] = e.CriadoPor?.ToString();
                return l;
            }).ToArray();
            var tarefas = d.Tarefas.Select(t =>
            {
                var l = EquipaJson.Linha(t);
                l["id"] = t.Id;
                return l;
            }).ToArray();
            var avisos = d.Avisos.Select(a => new Dictionary<string, object>
            {
                ["id"] = a.Id, ["texto"] = a.Texto, ["criado_por"] = a.CriadoPor?.ToString(), ["criado_em"] = Iso(a.CriadoEmUtc),
            }).ToArray();
            var membros = d.Membros.Select(m => new Dictionary<string, object> { ["id"] = m.Id.ToString(), ["nome"] = m.Nome }).ToArray();
            Cofre.Guardar(path, Json.Serialize(new Dictionary<string, object>
            {
                ["eventos"] = eventos, ["tarefas"] = tarefas, ["avisos"] = avisos, ["membros"] = membros, ["lido_em"] = Iso(d.LidoEmUtc),
            }));
        }

        public static EquipaDados Ler(string path)
        {
            var texto = Cofre.Ler(path);
            if (texto == null) return null;
            try
            {
                if (!(Json.DeserializeObject(texto) is Dictionary<string, object> d)) return null;
                List<Dictionary<string, object>> Lista(string k) =>
                    d.TryGetValue(k, out var v) && v is object[] a ? a.OfType<Dictionary<string, object>>().ToList() : new List<Dictionary<string, object>>();
                return new EquipaDados
                {
                    Eventos = Lista("eventos").Select(EquipaJson.Evento).ToList(),
                    Tarefas = Lista("tarefas").Select(EquipaJson.Tarefa).ToList(),
                    Avisos = Lista("avisos").Select(EquipaJson.Aviso).ToList(),
                    Membros = Lista("membros").Select(EquipaJson.Membro).ToList(),
                    LidoEmUtc = DateTimeOffset.TryParse(EquipaJson.Texto(d, "lido_em") ?? "", CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal, out var o) ? o.UtcDateTime : DateTime.MinValue,
                };
            }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }
    }
}

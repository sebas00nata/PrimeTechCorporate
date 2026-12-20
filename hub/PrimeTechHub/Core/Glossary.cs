using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    public class GlossaryTerm
    {
        public string Termo { get; set; }
        public string Explicacao { get; set; }
        public string Exemplo { get; set; }
    }

    /// <summary>Termos técnicos explicados em palavras simples (hub/glossario.json, que vai também dentro do .exe).</summary>
    public static class Glossary
    {
        public const string FileName = "glossario.json";
        private const string DefaultResource = "glossario.padrao.json";

        private class Doc { public List<GlossaryTerm> Termos { get; set; } }

        public static List<GlossaryTerm> Parse(string json)
        {
            Doc d;
            try { d = new JavaScriptSerializer().Deserialize<Doc>(json ?? ""); }
            catch (Exception e) { throw new FormatException("O glossario.json não está bem escrito: " + e.Message, e); }

            return (d?.Termos ?? new List<GlossaryTerm>())
                .Where(t => t != null && !string.IsNullOrWhiteSpace(t.Termo))
                .OrderBy(t => TextSearch.Normalize(t.Termo), StringComparer.Ordinal)
                .ToList();
        }

        public static List<GlossaryTerm> LoadDefault()
        {
            using (var s = typeof(Glossary).Assembly.GetManifestResourceStream(DefaultResource))
            using (var r = new StreamReader(s))
                return Parse(r.ReadToEnd());
        }

        /// <summary>Lê hub/glossario.json da cópia; se faltar ou estiver mal escrito, usa o que vem no .exe.</summary>
        public static List<GlossaryTerm> LoadFrom(string root)
        {
            try
            {
                var path = Path.Combine(root, "hub", FileName);
                if (File.Exists(path)) return Parse(File.ReadAllText(path));
            }
            catch (FormatException) { }
            catch (IOException) { }
            return LoadDefault();
        }

        public static bool Matches(GlossaryTerm t, string query) =>
            TextSearch.Matches(query, t.Termo, t.Explicacao, t.Exemplo);
    }
}

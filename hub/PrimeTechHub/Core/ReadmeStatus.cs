using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PrimeTechHub.Core
{
    public enum StatusLevel { Feito, EmCurso, PorFazer }

    public class StatusRow
    {
        public string Parte { get; set; }
        public string Estado { get; set; }
        public string Notas { get; set; }
        public StatusLevel Nivel { get; set; }
    }

    public class StatusInfo
    {
        public List<StatusRow> Linhas { get; } = new List<StatusRow>();
        /// <summary>"Atualizado a …", ou null.</summary>
        public string Atualizado { get; set; }

        public int Count(StatusLevel nivel) => Linhas.Count(l => l.Nivel == nivel);
    }

    /// <summary>
    /// Lê a secção "Estado do projeto" do README (entre &lt;!-- estado:inicio --&gt; e &lt;!-- estado:fim --&gt;),
    /// que é escrita para quem não conhece o projeto. Se faltar ou estiver mal formada, devolve uma lista vazia.
    /// </summary>
    public static class ReadmeStatus
    {
        private const string Inicio = "<!-- estado:inicio -->";
        private const string Fim = "<!-- estado:fim -->";

        public static StatusInfo Parse(string readme)
        {
            var info = new StatusInfo();
            if (string.IsNullOrEmpty(readme)) return info;
            int a = readme.IndexOf(Inicio, StringComparison.Ordinal);
            int b = a < 0 ? -1 : readme.IndexOf(Fim, a, StringComparison.Ordinal);
            if (a < 0 || b < 0) return info;

            var lines = readme.Substring(a + Inicio.Length, b - a - Inicio.Length)
                .Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).ToList();

            var rows = lines.Where(l => l.StartsWith("|")).ToList();
            // 1.ª linha = cabeçalho, 2.ª = separador (|---|---|)
            foreach (var row in rows.Skip(2))
            {
                var c = Cells(row);
                if (c.Count < 2 || string.IsNullOrWhiteSpace(c[0])) continue;
                var estado = StripSymbols(c[1]);
                info.Linhas.Add(new StatusRow
                {
                    Parte = Plain(c[0]),
                    Estado = estado,
                    Notas = c.Count > 2 ? Plain(c[2]) : "",
                    Nivel = LevelOf(estado),
                });
            }

            var upd = lines.FirstOrDefault(l => l.Length > 2 && l.StartsWith("_") && l.EndsWith("_"));
            if (upd != null) info.Atualizado = upd.Trim('_').Trim();
            return info;
        }

        private static StatusLevel LevelOf(string estado)
        {
            var e = TextSearch.Normalize(estado);
            if (e.Contains("por fazer")) return StatusLevel.PorFazer;
            if (e.StartsWith("feito") || e == "concluido" || e == "pronto") return StatusLevel.Feito;
            return StatusLevel.EmCurso;
        }

        private static List<string> Cells(string row)
        {
            var t = row.Trim();
            if (t.StartsWith("|")) t = t.Substring(1);
            if (t.EndsWith("|")) t = t.Substring(0, t.Length - 1);
            return t.Split('|').Select(s => s.Trim()).ToList();
        }

        /// <summary>Tira os símbolos do início (✅ 🟡 ⬜) e fica com o texto.</summary>
        private static string StripSymbols(string s)
        {
            int i = 0;
            while (i < s.Length && !char.IsLetterOrDigit(s[i])) i++;
            return Plain(s.Substring(i));
        }

        /// <summary>Tira a marcação simples de Markdown (negrito, código, ligações).</summary>
        private static string Plain(string s)
        {
            s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1");
            return s.Replace("**", "").Replace("`", "").Trim();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace PrimeTechHub.Core
{
    /// <summary>
    /// Markdown → HTML simples, para ver os README dentro do Hub.
    /// Cobre títulos, listas, citações, blocos de código, código em linha, negrito, itálico, ligações e tabelas.
    /// Todo o texto é escapado: HTML escrito no Markdown aparece como texto e nunca corre.
    /// </summary>
    public static class Markdown
    {
        private static readonly Regex Heading = new Regex(@"^(#{1,6})\s+(.*?)\s*#*\s*$");
        private static readonly Regex ListItem = new Regex(@"^\s*([-*+]|\d+[.)])\s+");
        private static readonly Regex Ordered = new Regex(@"^\s*\d+[.)]\s+");
        private static readonly Regex HtmlOnly = new Regex(@"^\s*</?[a-zA-Z][^<>]*>\s*$");
        private static readonly Regex Rule = new Regex(@"^\s*([-*_])(\s*\1){2,}\s*$");
        private static readonly Regex Link = new Regex(@"\[([^\]]+)\]\(([^)\s]+)\)");
        private static readonly Regex TableSeparator = new Regex(@"^\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?$");

        public static string ToHtml(string md)
        {
            var lines = (md ?? "").Replace("\r\n", "\n").Split('\n');
            var sb = new StringBuilder();
            int i = 0;

            while (i < lines.Length)
            {
                var line = lines[i];

                if (string.IsNullOrWhiteSpace(line)) { i++; continue; }

                // Linhas só com uma etiqueta HTML (<div align="center">, <img …>) não se mostram.
                if (HtmlOnly.IsMatch(line)) { i++; continue; }

                if (Rule.IsMatch(line)) { sb.Append("<hr>\n"); i++; continue; }

                if (line.TrimStart().StartsWith("```"))
                {
                    i++;
                    sb.Append("<pre><code>");
                    while (i < lines.Length && !lines[i].TrimStart().StartsWith("```"))
                        sb.Append(Esc(lines[i++])).Append('\n');
                    sb.Append("</code></pre>\n");
                    i++; // fecho ```
                    continue;
                }

                var h = Heading.Match(line);
                if (h.Success)
                {
                    int n = h.Groups[1].Length;
                    sb.Append("<h").Append(n).Append('>').Append(Inline(h.Groups[2].Value)).Append("</h").Append(n).Append(">\n");
                    i++;
                    continue;
                }

                if (IsTableStart(lines, i))
                {
                    sb.Append("<table><thead><tr>");
                    foreach (var c in Cells(lines[i])) sb.Append("<th>").Append(Inline(c)).Append("</th>");
                    sb.Append("</tr></thead><tbody>");
                    i += 2;
                    while (i < lines.Length && lines[i].Contains("|") && !string.IsNullOrWhiteSpace(lines[i]))
                    {
                        sb.Append("<tr>");
                        foreach (var c in Cells(lines[i])) sb.Append("<td>").Append(Inline(c)).Append("</td>");
                        sb.Append("</tr>");
                        i++;
                    }
                    sb.Append("</tbody></table>\n");
                    continue;
                }

                if (ListItem.IsMatch(line))
                {
                    var tag = Ordered.IsMatch(line) ? "ol" : "ul";
                    sb.Append('<').Append(tag).Append('>');
                    while (i < lines.Length && ListItem.IsMatch(lines[i]))
                    {
                        sb.Append("<li>").Append(Inline(ListItem.Replace(lines[i], "", 1))).Append("</li>");
                        i++;
                    }
                    sb.Append("</").Append(tag).Append(">\n");
                    continue;
                }

                if (line.TrimStart().StartsWith(">"))
                {
                    var quote = new List<string>();
                    while (i < lines.Length && lines[i].TrimStart().StartsWith(">"))
                        quote.Add(lines[i++].TrimStart().Substring(1).Trim());
                    sb.Append("<blockquote><p>").Append(Inline(string.Join(" ", quote))).Append("</p></blockquote>\n");
                    continue;
                }

                // Parágrafo: esta linha mais as seguintes até uma linha vazia ou outro bloco.
                var para = new List<string> { line.Trim() };
                i++;
                while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]) && !IsBlockStart(lines, i))
                    para.Add(lines[i++].Trim());
                sb.Append("<p>").Append(Inline(string.Join(" ", para))).Append("</p>\n");
            }

            return sb.ToString();
        }

        /// <summary>Página completa, com as cores do Hub.</summary>
        public static string Page(string title, string markdown)
        {
            return "<!DOCTYPE html><html lang=\"pt-PT\"><head><meta charset=\"utf-8\"><title>" + Esc(title) + "</title><style>" +
                   "body{margin:0;background:#0b1220;color:#dbe4f3;font:15px/1.65 'Segoe UI',sans-serif}" +
                   "main{max-width:860px;margin:0 auto;padding:36px 40px 80px}" +
                   "h1,h2,h3,h4{color:#fff;line-height:1.25;margin:1.6em 0 .5em}h1{font-size:28px;margin-top:0}" +
                   "h2{font-size:21px;border-bottom:1px solid #1e2a44;padding-bottom:6px}" +
                   "a{color:#38bdf8}code{background:#16213a;border-radius:4px;padding:1px 5px;font:13px Consolas,monospace}" +
                   "pre{background:#111a2e;border:1px solid #1e2a44;border-radius:8px;padding:14px;overflow:auto}pre code{background:none;padding:0}" +
                   "table{border-collapse:collapse;margin:1em 0}th,td{border:1px solid #1e2a44;padding:6px 10px;text-align:left}th{background:#111a2e}" +
                   "blockquote{margin:1em 0;padding:2px 16px;border-left:3px solid #38bdf8;color:#9fb0cc}" +
                   "</style></head><body><main>" + ToHtml(markdown) + "</main></body></html>";
        }

        private static bool IsTableStart(string[] lines, int i) =>
            lines[i].Contains("|") && i + 1 < lines.Length && TableSeparator.IsMatch(lines[i + 1].Trim());

        private static bool IsBlockStart(string[] lines, int i)
        {
            var l = lines[i];
            return l.TrimStart().StartsWith("```") || Heading.IsMatch(l) || ListItem.IsMatch(l)
                   || l.TrimStart().StartsWith(">") || IsTableStart(lines, i) || HtmlOnly.IsMatch(l) || Rule.IsMatch(l);
        }

        private static IEnumerable<string> Cells(string row)
        {
            var t = row.Trim();
            if (t.StartsWith("|")) t = t.Substring(1);
            if (t.EndsWith("|")) t = t.Substring(0, t.Length - 1);
            return t.Split('|').Select(c => c.Trim());
        }

        private static string Inline(string s)
        {
            // As ligações tratam-se primeiro (o nome pode ter `código`); ficam guardadas e trocadas por marcas.
            var links = new List<string>();
            s = Link.Replace(s, m =>
            {
                var text = InlineText(m.Groups[1].Value);
                var url = Esc(m.Groups[2].Value);
                links.Add(IsSafeUrl(url) ? "<a href=\"" + url + "\">" + text + "</a>" : text);
                return "\u0001" + (links.Count - 1) + "\u0002";
            });
            var html = InlineText(s);
            return Regex.Replace(html, "\u0001(\\d+)\u0002", m => links[int.Parse(m.Groups[1].Value)]);
        }

        private static string InlineText(string s)
        {
            // Partes ímpares (entre `) são código: só se escapam.
            var parts = s.Split('`');
            var sb = new StringBuilder();
            for (int k = 0; k < parts.Length; k++)
            {
                bool isCode = k % 2 == 1 && k < parts.Length - 1;
                if (isCode)
                {
                    sb.Append("<code>").Append(Esc(parts[k])).Append("</code>");
                    continue;
                }
                var t = Esc(k % 2 == 1 ? "`" + parts[k] : parts[k]);
                t = Regex.Replace(t, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
                t = Regex.Replace(t, @"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])", "<em>$1</em>");
                sb.Append(t);
            }
            return sb.ToString();
        }

        private static bool IsSafeUrl(string url)
        {
            var u = WebUtility.HtmlDecode(url).Trim().ToLowerInvariant();
            int colon = u.IndexOf(':');
            if (colon < 0) return true; // relativo ou #âncora
            var scheme = u.Substring(0, colon);
            return scheme == "http" || scheme == "https" || scheme == "mailto";
        }

        private static string Esc(string s) =>
            s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}

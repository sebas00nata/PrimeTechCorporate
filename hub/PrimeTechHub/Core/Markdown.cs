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
        private static readonly Regex Alert = new Regex(@"^\[!(NOTE|TIP|IMPORTANT|WARNING|CAUTION)\]\s*$", RegexOptions.IgnoreCase);

        private static string AlertLabel(string kind)
        {
            switch (kind.ToUpperInvariant())
            {
                case "NOTE": return "Nota";
                case "TIP": return "Dica";
                case "IMPORTANT": return "Importante";
                default: return "Atenção";
            }
        }

        private static readonly Regex TableSeparator = new Regex(@"^\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?$");

        /// <summary>Um título da página, para o índice.</summary>
        public class TocEntry
        {
            public int Level { get; set; }
            public string Id { get; set; }
            public string Text { get; set; }
        }

        public static string ToHtml(string md) => ToHtml(md, new List<TocEntry>());

        public static string ToHtml(string md, List<TocEntry> toc)
        {
            var lines = (md ?? "").Replace("\r\n", "\n").Split('\n');
            var sb = new StringBuilder();
            var ids = new Dictionary<string, int>();
            int i = 0;

            while (i < lines.Length)
            {
                var line = lines[i];

                if (string.IsNullOrWhiteSpace(line)) { i++; continue; }

                // Linhas só com uma etiqueta HTML (<div align="center">, <img …>) não se mostram.
                if (HtmlOnly.IsMatch(line)) { i++; continue; }

                if (Rule.IsMatch(line)) { sb.Append("<hr>\n"); i++; continue; }

                if (line.TrimStart().StartsWith("```mermaid"))
                {
                    // Os diagramas Mermaid só se desenham no GitHub: aqui fica uma nota em vez do código.
                    i++;
                    while (i < lines.Length && !lines[i].TrimStart().StartsWith("```")) i++;
                    i++;
                    sb.Append("<p class=\"nota\">Aqui há um diagrama que só se vê no GitHub.</p>\n");
                    continue;
                }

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
                    var inner = Inline(h.Groups[2].Value);
                    var text = WebUtility.HtmlDecode(Regex.Replace(inner, "<[^>]+>", ""));
                    var id = UniqueId(Slug(text), ids);
                    toc.Add(new TocEntry { Level = n, Id = id, Text = text });
                    sb.Append("<h").Append(n).Append(" id=\"").Append(id).Append("\">").Append(inner).Append("</h").Append(n).Append(">\n");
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
                    // Avisos do GitHub: > [!NOTE], > [!TIP], > [!IMPORTANT], > [!WARNING], > [!CAUTION]
                    var alert = quote.Count > 0 ? Alert.Match(quote[0]) : Match.Empty;
                    if (alert.Success)
                    {
                        quote.RemoveAt(0);
                        sb.Append("<blockquote class=\"aviso\"><p><strong>").Append(AlertLabel(alert.Groups[1].Value)).Append("</strong> ")
                          .Append(Inline(string.Join(" ", quote))).Append("</p></blockquote>\n");
                        continue;
                    }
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

        /// <summary>
        /// Página completa para ler no Hub: letra confortável, índice ao lado (títulos ## e ###) e,
        /// com <paramref name="baseHref"/>, ligações e imagens relativas à pasta do documento.
        /// </summary>
        public static string Page(string title, string markdown, string baseHref = null)
        {
            var toc = new List<TocEntry>();
            var body = ToHtml(markdown, toc);
            var itens = toc.Where(t => t.Level == 2 || t.Level == 3).ToList();

            var nav = new StringBuilder();
            if (itens.Count > 0)
            {
                nav.Append("<nav class=\"indice\"><p>Nesta página</p>");
                foreach (var t in itens)
                    nav.Append("<a href=\"#").Append(t.Id).Append('"').Append(t.Level == 3 ? " class=\"sub\"" : "")
                       .Append('>').Append(Esc(t.Text)).Append("</a>");
                nav.Append("</nav>");
            }

            return "<!DOCTYPE html><html lang=\"pt-PT\"><head><meta charset=\"utf-8\">" +
                   (string.IsNullOrEmpty(baseHref) ? "" : "<base href=\"" + Esc(baseHref) + "\">") +
                   "<title>" + Esc(title) + "</title><style>" + PageCss + "</style></head><body>" +
                   "<div class=\"leitura\">" + nav + "<main>" + body + "</main></div>" +
                   "<script>" + PageJs + "</script></body></html>";
        }

        private const string PageCss =
            ":root{color-scheme:dark}html{scroll-behavior:smooth}" +
            "::-webkit-scrollbar{width:12px}::-webkit-scrollbar-track{background:#0b1220}" +
            "::-webkit-scrollbar-thumb{background:#24324f;border-radius:6px;border:3px solid #0b1220}::-webkit-scrollbar-thumb:hover{background:#3d5280}" +
            "body{margin:0;background:#0b1220;color:#d5deee;font:17px/1.75 'Segoe UI Variable Text','Segoe UI',sans-serif}" +
            ".leitura{display:flex;justify-content:center;gap:56px;padding:48px 40px 120px}" +
            "main{max-width:740px;min-width:0;flex:1;animation:entra .25s ease-out}" +
            "@keyframes entra{from{opacity:0;transform:translateY(8px)}to{opacity:1;transform:none}}" +
            "@media (prefers-reduced-motion:reduce){main{animation:none}html{scroll-behavior:auto}}" +
            ".indice{position:sticky;top:40px;align-self:flex-start;width:230px;max-height:calc(100vh - 80px);overflow:auto;" +
            "font-size:14px;line-height:1.45;border-left:1px solid #1e2a44}" +
            ".indice p{margin:0 0 10px 14px;color:#8c9bb5;font-size:12px;letter-spacing:.08em;text-transform:uppercase}" +
            ".indice a{display:block;padding:6px 12px;margin-left:-1px;border-left:2px solid transparent;color:#8c9bb5;text-decoration:none;transition:color .15s,border-color .15s}" +
            ".indice a.sub{padding-left:26px;font-size:13px}" +
            ".indice a:hover{color:#e6edf8}.indice a.ativo{color:#38bdf8;border-left-color:#38bdf8}" +
            "@media (max-width:1000px){.indice{display:none}}" +
            "h1,h2,h3,h4{color:#fff;line-height:1.3;margin:2em 0 .6em;scroll-margin-top:24px}" +
            "h1{font:600 34px/1.2 'Segoe UI Variable Display','Segoe UI',sans-serif;margin-top:0}" +
            "h2{font-size:24px;border-bottom:1px solid #1e2a44;padding-bottom:8px}h3{font-size:19px}" +
            "p,ul,ol{margin:0 0 1.1em}li{margin:.3em 0}strong{color:#fff}" +
            "a{color:#38bdf8;text-underline-offset:3px}" +
            "code{background:#16213a;border-radius:5px;padding:2px 6px;font:14px Consolas,monospace;color:#e6edf8}" +
            "pre{background:#111a2e;border:1px solid #1e2a44;border-radius:10px;padding:16px;overflow:auto;line-height:1.5}pre code{background:none;padding:0}" +
            "table{border-collapse:collapse;margin:1.4em 0;width:100%;font-size:15px}" +
            "th,td{border-bottom:1px solid #1e2a44;padding:10px 12px;text-align:left;vertical-align:top}th{color:#8c9bb5;font-weight:600}" +
            "blockquote{margin:1.4em 0;padding:12px 18px;border-left:3px solid #38bdf8;background:#111a2e;border-radius:0 10px 10px 0;color:#c4d0e4}" +
            "blockquote p{margin:0}blockquote.aviso{border-left-color:#f5b54a}blockquote.aviso strong{color:#f5b54a;margin-right:6px}" +
            ".nota{color:#8c9bb5;font-style:italic;border:1px dashed #2a3a5c;border-radius:10px;padding:12px 16px}hr{border:0;border-top:1px solid #1e2a44;margin:2.4em 0}img{max-width:100%}" +
            "@media print{body{background:#fff;color:#111}h1,h2,h3,h4,strong{color:#000}.indice{display:none}a{color:#0369a1}" +
            "code,pre,blockquote,th{background:#f1f5f9;color:#111}main{animation:none}.leitura{padding:0}}";

        // Índice: ir para o título sem sair da página (por causa do <base>) e marcar a secção que se está a ler.
        private const string PageJs =
            "(function(){var links=[].slice.call(document.querySelectorAll('.indice a'));" +
            "document.addEventListener('click',function(e){var a=e.target.closest&&e.target.closest('a[href^=\"#\"]');" +
            "if(!a)return;var el=document.getElementById(a.getAttribute('href').slice(1));if(el){e.preventDefault();el.scrollIntoView();}});" +
            "if(!links.length||!window.IntersectionObserver)return;" +
            "var vis={};var io=new IntersectionObserver(function(es){es.forEach(function(x){vis[x.target.id]=x.isIntersecting;});" +
            "var atual=null;for(var i=0;i<links.length;i++){var id=links[i].getAttribute('href').slice(1);if(vis[id]){atual=id;break;}}" +
            "if(atual)links.forEach(function(l){l.classList.toggle('ativo',l.getAttribute('href')==='#'+atual);});},{rootMargin:'0px 0px -70% 0px'});" +
            "links.forEach(function(l){var el=document.getElementById(l.getAttribute('href').slice(1));if(el)io.observe(el);});})();";

        /// <summary>"O que é a PAP?" → "o-que-e-a-pap".</summary>
        private static string Slug(string text)
        {
            var sb = new StringBuilder();
            foreach (var ch in TextSearch.Normalize(text))
            {
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            var s = sb.ToString().Trim('-');
            return s.Length == 0 ? "secao" : s;
        }

        private static string UniqueId(string slug, Dictionary<string, int> ids)
        {
            if (!ids.TryGetValue(slug, out var n)) { ids[slug] = 1; return slug; }
            ids[slug] = ++n;
            return slug + "-" + n;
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
            // "//servidor/…" e "\\servidor\…" iam parar a uma pasta de rede (o browser trata "\" como "/").
            if (u.Length > 1 && (u[0] == '/' || u[0] == '\\') && (u[1] == '/' || u[1] == '\\')) return false;
            int colon = u.IndexOf(':');
            if (colon < 0) return true; // relativo ou #âncora
            var scheme = u.Substring(0, colon);
            return scheme == "http" || scheme == "https" || scheme == "mailto";
        }

        private static string Esc(string s) =>
            s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}

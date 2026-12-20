using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PrimeTechHub.Core
{
    public enum ActionKind { VsCode, VisualStudio, Browser, Viewer, Shell, Folder }

    public sealed class ProjectAction
    {
        public ProjectAction(string rotulo, ActionKind kind, string alvo, bool principal)
        {
            Rotulo = rotulo; Kind = kind; Alvo = alvo; Principal = principal;
        }

        public string Rotulo { get; }
        public ActionKind Kind { get; }
        /// <summary>Pasta, ficheiro ou endereço.</summary>
        public string Alvo { get; }
        public bool Principal { get; }
    }

    public static class ProjectActions
    {
        private static readonly string[] ViewerExtensions = { ".html", ".htm", ".pdf", ".md", ".png", ".jpg", ".jpeg", ".svg" };

        // Ficheiros que "Abrir" passa ao programa do Windows. Nada que corra código (.exe, .bat, .lnk, .hta…):
        // na cópia local, o projetos.json vem do GitHub e não deve poder pôr nada a correr neste PC.
        private static readonly string[] ShellExtensions =
            { ".drawio", ".odt", ".ods", ".odp", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".txt", ".csv", ".gif", ".webp", ".mp4" };

        /// <summary>Caminho completo dentro do repositório, ou null se for inválido ou sair da pasta do repositório.</summary>
        public static string FullPath(string root, string relativo)
        {
            if (string.IsNullOrWhiteSpace(relativo)) return null;
            try
            {
                var rel = relativo.Replace('/', Path.DirectorySeparatorChar);
                if (Path.IsPathRooted(rel)) return null;
                var baseDir = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var full = Path.GetFullPath(Path.Combine(baseDir, rel));
                var fullDir = full.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                return fullDir.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase) ? full.TrimEnd(Path.DirectorySeparatorChar) : null;
            }
            catch (ArgumentException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (PathTooLongException) { return null; }
        }

        /// <summary>
        /// O caminho absoluto fica dentro do repositório (ou é a própria raiz)? Pastas de rede (\\servidor\…)
        /// e caminhos especiais (\\?\…) nunca contam: abri-los ligava o PC a outro computador.
        /// </summary>
        public static bool IsInside(string root, string caminho)
        {
            if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(caminho)) return false;
            if (caminho.StartsWith(@"\\") || caminho.StartsWith("//")) return false;
            try
            {
                if (!Path.IsPathRooted(caminho)) return false;
                var baseDir = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var full = Path.GetFullPath(caminho).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                return full.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (PathTooLongException) { return false; }
        }

        public static bool Exists(Project p, string root)
        {
            var f = FullPath(root, p.Caminho);
            return f != null && (File.Exists(f) || Directory.Exists(f));
        }

        /// <summary>Só endereços http/https contam como site publicado.</summary>
        public static string SafeOnline(string online)
        {
            if (string.IsNullOrWhiteSpace(online)) return null;
            return Uri.TryCreate(online.Trim(), UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)
                ? u.AbsoluteUri
                : null;
        }

        public static bool OpensInViewer(string path) =>
            ViewerExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Os botões do cartão, por ordem; o primeiro é o principal.
        /// No modo simples (gestão) só há botões para ver e ler; o modo programador junta código e pastas.
        /// </summary>
        public static List<ProjectAction> For(Project p, string root, bool temVisualStudio, bool programador)
        {
            var path = FullPath(root, p.Caminho);
            var acoes = new List<(string Rotulo, ActionKind Kind, string Alvo)>();
            if (path == null) return new List<ProjectAction>(); // caminho inválido ou fora do repositório

            var online = SafeOnline(p.Online);
            var readme = ReadmeOf(p, root);

            switch (p.Tipo)
            {
                case "site":
                    if (online != null)
                        acoes.Add(("Ver site", ActionKind.Browser, online));
                    else if (File.Exists(Path.Combine(path, "index.html")))
                        acoes.Add(("Ver no computador", ActionKind.Shell, Path.Combine(path, "index.html")));
                    if (readme != null) acoes.Add(("Ler sobre isto", ActionKind.Viewer, readme));
                    if (programador)
                    {
                        acoes.Add(("Abrir código", ActionKind.VsCode, path));
                        acoes.Add(("Pasta", ActionKind.Folder, path));
                    }
                    break;

                case "documento":
                    if (OpensInViewer(path))
                        acoes.Add(("Abrir", ActionKind.Viewer, path));
                    else if (ShellExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                        acoes.Add(("Abrir", ActionKind.Shell, path));
                    if (online != null) acoes.Add(("Ver online", ActionKind.Browser, online));
                    if (programador) acoes.Add(("Pasta", ActionKind.Folder, Path.GetDirectoryName(path)));
                    break;

                default: // app, codigo e tipos desconhecidos
                    if (readme != null) acoes.Add(("Ler sobre isto", ActionKind.Viewer, readme));
                    if (programador)
                    {
                        var solucao = p.Tipo == "app" ? FullPath(root, p.Abrir) : null;
                        if (p.Tipo == "app" && temVisualStudio && solucao != null)
                        {
                            acoes.Add(("Abrir projeto", ActionKind.VisualStudio, solucao));
                            acoes.Add(("VS Code", ActionKind.VsCode, path));
                        }
                        else
                        {
                            acoes.Add((p.Tipo == "app" ? "Abrir projeto" : "Abrir código", ActionKind.VsCode, path));
                        }
                        acoes.Add(("Pasta", ActionKind.Folder, path));
                    }
                    break;
            }

            return acoes.Select((a, i) => new ProjectAction(a.Rotulo, a.Kind, a.Alvo, i == 0)).ToList();
        }

        /// <summary>O README.md da pasta do projeto (para "Ler sobre isto"), ou null.</summary>
        public static string ReadmeOf(Project p, string root)
        {
            var path = FullPath(root, p.Caminho);
            if (path == null || !Directory.Exists(path)) return null;
            var readme = Path.Combine(path, "README.md");
            return File.Exists(readme) ? readme : null;
        }

        /// <summary>Nome curto do tipo, para a etiqueta do cartão.</summary>
        public static string TipoLabel(string tipo)
        {
            switch (tipo)
            {
                case "site": return "SITE";
                case "app": return "APP";
                case "documento": return "DOCUMENTO";
                default: return "CÓDIGO";
            }
        }
    }
}

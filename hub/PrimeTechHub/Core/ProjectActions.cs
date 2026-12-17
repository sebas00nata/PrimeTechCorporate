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

        /// <summary>Os botões do cartão, por ordem. O primeiro é o principal.</summary>
        public static List<ProjectAction> For(Project p, string root, bool temVisualStudio)
        {
            var path = FullPath(root, p.Caminho);
            var list = new List<ProjectAction>();
            if (path == null) return list; // caminho inválido ou fora do repositório: o cartão fica sem botões

            var online = SafeOnline(p.Online);
            switch (p.Tipo)
            {
                case "site":
                    list.Add(new ProjectAction("Abrir código", ActionKind.VsCode, path, true));
                    if (online != null)
                        list.Add(new ProjectAction("Ver site", ActionKind.Browser, online, false));
                    list.Add(new ProjectAction("Pasta", ActionKind.Folder, path, false));
                    break;

                case "app":
                    var solucao = FullPath(root, p.Abrir);
                    if (temVisualStudio && solucao != null)
                    {
                        list.Add(new ProjectAction("Abrir projeto", ActionKind.VisualStudio, solucao, true));
                        list.Add(new ProjectAction("VS Code", ActionKind.VsCode, path, false));
                    }
                    else
                    {
                        list.Add(new ProjectAction("Abrir projeto", ActionKind.VsCode, path, true));
                    }
                    list.Add(new ProjectAction("Pasta", ActionKind.Folder, path, false));
                    break;

                case "documento":
                    if (OpensInViewer(path))
                        list.Add(new ProjectAction("Abrir", ActionKind.Viewer, path, true));
                    else if (ShellExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                        list.Add(new ProjectAction("Abrir", ActionKind.Shell, path, true));
                    if (online != null)
                        list.Add(new ProjectAction("Ver online", ActionKind.Browser, online, false));
                    list.Add(new ProjectAction("Pasta", ActionKind.Folder, Path.GetDirectoryName(path), list.Count == 0));
                    break;

                default: // codigo e tipos desconhecidos
                    list.Add(new ProjectAction("Abrir código", ActionKind.VsCode, path, true));
                    list.Add(new ProjectAction("Pasta", ActionKind.Folder, path, false));
                    break;
            }
            return list;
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

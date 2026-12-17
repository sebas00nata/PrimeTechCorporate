using System.IO;

namespace PrimeTechHub.Core
{
    public enum HubMode
    {
        /// <summary>O Hub está dentro de um clone do repositório: abre as pastas verdadeiras, para fazer commits.</summary>
        Colaborador,
        /// <summary>Não há clone: o Hub usa uma cópia descarregada do GitHub.</summary>
        CopiaLocal,
    }

    public class RepoInfo
    {
        public string Root { get; set; }
        public HubMode Mode { get; set; }
        /// <summary>Ramo atual (só no modo Colaborador).</summary>
        public string Branch { get; set; }
    }

    public static class RepoLocator
    {
        /// <summary>Sobe pelas pastas a partir de <paramref name="startDir"/> até encontrar a pasta que tem hub/projetos.json (a raiz do repositório). Devolve null se não houver.</summary>
        public static RepoInfo Find(string startDir)
        {
            var d = new DirectoryInfo(startDir);
            while (d != null)
            {
                if (File.Exists(Path.Combine(d.FullName, Catalog.RelativePath)))
                {
                    var git = Path.Combine(d.FullName, ".git");
                    // Numa worktree, .git é um ficheiro com "gitdir: …".
                    bool isGit = Directory.Exists(git) || File.Exists(git);
                    return new RepoInfo
                    {
                        Root = d.FullName,
                        Mode = isGit ? HubMode.Colaborador : HubMode.CopiaLocal,
                        Branch = isGit ? ReadBranch(git) : null,
                    };
                }
                d = d.Parent;
            }
            return null;
        }

        private static string ReadBranch(string git)
        {
            try
            {
                var gitDir = git;
                if (File.Exists(git))
                {
                    var line = File.ReadAllText(git).Trim();
                    if (!line.StartsWith("gitdir:")) return null;
                    gitDir = line.Substring("gitdir:".Length).Trim();
                    if (!Path.IsPathRooted(gitDir))
                        gitDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(git), gitDir));
                }
                var head = File.ReadAllText(Path.Combine(gitDir, "HEAD")).Trim();
                const string prefix = "ref: refs/heads/";
                return head.StartsWith(prefix) ? head.Substring(prefix.Length) : "(sem ramo)";
            }
            catch (IOException) { return null; }
            catch (System.UnauthorizedAccessException) { return null; }
        }
    }
}

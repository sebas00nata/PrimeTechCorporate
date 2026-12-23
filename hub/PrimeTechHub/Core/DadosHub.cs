using System;
using System.Collections.Generic;
using System.IO;

namespace PrimeTechHub.Core
{
    /// <summary>
    /// Tudo o que o Hub lê do disco para se mostrar. Não toca na janela, por isso lê-se noutra linha de execução
    /// enquanto a janela se cria.
    /// </summary>
    public sealed class DadosHub
    {
        public Catalog Catalogo { get; private set; }
        /// <summary>O que correu mal com o projetos.json, ou null.</summary>
        public string Aviso { get; private set; }
        public List<GlossaryTerm> Glossario { get; private set; }
        public Cronograma Cronograma { get; private set; }
        /// <summary>A secção "Estado do projeto" do README (vazia se não houver).</summary>
        public StatusInfo Estado { get; private set; }
        /// <summary>Os vídeos do BussTrack que esta cópia tem.</summary>
        public List<Video> Videos { get; private set; }

        public static DadosHub Ler(string root)
        {
            var d = new DadosHub
            {
                Catalogo = Catalog.LoadFrom(root, out var aviso),
                Glossario = Glossary.LoadFrom(root),
                Cronograma = Cronograma.LoadFrom(root),
                Estado = LerEstado(Path.Combine(root, "README.md")),
                Videos = Core.Videos.Ler(root),
            };
            d.Aviso = aviso;
            return d;
        }

        private static StatusInfo LerEstado(string readme)
        {
            try { return File.Exists(readme) ? ReadmeStatus.Parse(File.ReadAllText(readme)) : new StatusInfo(); }
            catch (IOException) { return new StatusInfo(); }
            catch (UnauthorizedAccessException) { return new StatusInfo(); }
        }
    }

    /// <summary>A leitura do arranque: onde está o repositório e, se houver, os dados dele.</summary>
    public sealed class LeituraInicial
    {
        public RepoInfo Repo { get; private set; }
        public DadosHub Dados { get; private set; }

        public static LeituraInicial Ler(string pastaDoExe)
        {
            var repo = RepoLocator.Find(pastaDoExe);
            // O .exe está sozinho: usa a cópia local, se já houver uma.
            if (repo == null && LocalCopy.Exists) repo = new RepoInfo { Root = LocalCopy.Folder, Mode = HubMode.CopiaLocal };
            return new LeituraInicial { Repo = repo, Dados = repo == null ? null : DadosHub.Ler(repo.Root) };
        }
    }
}

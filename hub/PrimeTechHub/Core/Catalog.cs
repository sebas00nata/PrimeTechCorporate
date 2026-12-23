using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    /// <summary>Um projeto da lista (uma entrada do projetos.json).</summary>
    public class Project
    {
        public string Nome { get; set; }
        public string Descricao { get; set; }
        public string Grupo { get; set; }
        /// <summary>Título por baixo do qual aparece na página do grupo (opcional).</summary>
        public string Seccao { get; set; }
        /// <summary>site, app, codigo ou documento.</summary>
        public string Tipo { get; set; }
        /// <summary>Pasta ou ficheiro, relativo à raiz do repositório (com /).</summary>
        public string Caminho { get; set; }
        /// <summary>Ficheiro a abrir no Visual Studio (só tipo app).</summary>
        public string Abrir { get; set; }
        /// <summary>Endereço publicado (opcional).</summary>
        public string Online { get; set; }

        // ---- Ficha do projeto, em linguagem simples (para quem não programa) ----
        /// <summary>O que é, numa ou duas frases.</summary>
        public string OQueE { get; set; }
        /// <summary>Para que serve.</summary>
        public string ParaQueServe { get; set; }
        /// <summary>Passos curtos para ver ou usar.</summary>
        public List<string> ComoUsar { get; set; }
        /// <summary>Aparece em "Em destaque" no Início.</summary>
        public bool Destaque { get; set; }
        /// <summary>Botão grande do Início que abre este projeto: "apresentar" ou "perceber".</summary>
        public string Inicio { get; set; }
    }

    /// <summary>A lista de projetos, lida de hub/projetos.json no repositório.</summary>
    public class Catalog
    {
        public const string FileName = "projetos.json";
        /// <summary>Onde fica a lista, a partir da raiz do repositório (ao lado do PrimeTech Hub.exe).</summary>
        public static readonly string RelativePath = Path.Combine("hub", FileName);
        private const string DefaultResource = "projetos.padrao.json";

        public string Repositorio { get; set; }
        public string Ramo { get; set; }
        public List<Project> Projetos { get; set; }

        public static Catalog Parse(string json)
        {
            Catalog c;
            try
            {
                c = new JavaScriptSerializer().Deserialize<Catalog>(json ?? "");
            }
            catch (Exception e)
            {
                throw new FormatException("O projetos.json não está bem escrito: " + e.Message, e);
            }

            var projetos = (c?.Projetos ?? new List<Project>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Nome) && !string.IsNullOrWhiteSpace(p.Caminho))
                .ToList();
            if (projetos.Count == 0)
                throw new FormatException("O projetos.json não tem nenhum projeto com nome e caminho.");

            foreach (var p in projetos)
            {
                if (string.IsNullOrWhiteSpace(p.Grupo)) p.Grupo = "Outros";
                p.Seccao = (p.Seccao ?? "").Trim();
                p.Tipo = (p.Tipo ?? "codigo").Trim().ToLowerInvariant();
                p.ComoUsar = (p.ComoUsar ?? new List<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            }

            return new Catalog
            {
                Repositorio = string.IsNullOrWhiteSpace(c.Repositorio) ? "sebas00nata/PrimeTechCorporate" : c.Repositorio.Trim(),
                Ramo = string.IsNullOrWhiteSpace(c.Ramo) ? "main" : c.Ramo.Trim(),
                Projetos = projetos,
            };
        }

        /// <summary>Os projetos juntos pela secção, pela ordem em que aparecem na lista. Os que não têm secção ficam com o título vazio.</summary>
        public static List<IGrouping<string, Project>> Seccoes(IEnumerable<Project> projetos) => projetos.GroupBy(p => p.Seccao ?? "").ToList();

        /// <summary>O projeto ligado a um botão grande do Início ("apresentar", "perceber"), ou null.</summary>
        public Project FindInicio(string acao) =>
            Projetos.FirstOrDefault(p => string.Equals(p.Inicio, acao, StringComparison.OrdinalIgnoreCase));

        /// <summary>A lista que vai dentro do .exe (cópia do projetos.json do dia em que foi compilado).</summary>
        public static Catalog LoadDefault()
        {
            using (var s = typeof(Catalog).Assembly.GetManifestResourceStream(DefaultResource))
            using (var r = new StreamReader(s))
                return Parse(r.ReadToEnd());
        }

        /// <summary>Lê o projetos.json da pasta; se faltar ou estiver mal escrito, usa a lista embutida e explica em <paramref name="aviso"/>.</summary>
        public static Catalog LoadFrom(string root, out string aviso)
        {
            aviso = null;
            var path = Path.Combine(root, RelativePath);
            if (!File.Exists(path))
            {
                aviso = "Esta cópia não tem projetos.json: a usar a lista que vem com o Hub.";
                return LoadDefault();
            }
            try
            {
                return Parse(File.ReadAllText(path));
            }
            catch (FormatException e)
            {
                aviso = e.Message + " A usar a lista que vem com o Hub.";
                return LoadDefault();
            }
        }
    }
}

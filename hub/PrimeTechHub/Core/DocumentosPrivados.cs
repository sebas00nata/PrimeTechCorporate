using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PrimeTechHub.Core
{
    /// <summary>Um documento de negócio encontrado na pasta privada deste PC.</summary>
    public sealed class DocPrivado
    {
        public string Titulo { get; set; }
        public string Descricao { get; set; }
        /// <summary>Título por baixo do qual aparece na página Empresa.</summary>
        public string Seccao { get; set; }
        /// <summary>Caminho completo no PC.</summary>
        public string Caminho { get; set; }
        /// <summary>Em minúsculas, com o ponto (".pdf").</summary>
        public string Extensao { get; set; }
    }

    /// <summary>
    /// Os documentos de negócio da PrimeTech são privados: nunca vão para o repositório (que é público).
    /// O Hub procura-os numa pasta escolhida em cada PC (por exemplo, a pasta partilhada do OneDrive),
    /// por uma lista fixa de nomes. Ficheiros desconhecidos e dados pessoais nunca aparecem.
    /// </summary>
    public static class DocumentosPrivados
    {
        public const int Profundidade = 4;

        private const string Negocio = "Negócio", Pap = "Trabalho da PAP";

        // (secção, parte do nome sem acentos, título, descrição). A ordem conta: a primeira que coincidir ganha. O mesmo título pode ter vários nomes de ficheiro.
        private static readonly (string Seccao, string Chave, string Titulo, string Descricao)[] Conhecidos =
        {
            (Negocio, "apresentacao plano negocios", "Apresentação do plano de negócios", "Os diapositivos do plano de negócios."),
            (Negocio, "plano de negocios", "Plano de negócios", "O plano de negócios do BussTrack e da PrimeTech."),
            (Negocio, "projecoes financeiras", "Projeções financeiras", "As contas para os próximos anos: vendas, custos e resultados."),
            (Negocio, "orcamenta", "Exercício de orçamentação", "O orçamento e o plano de investimento."),
            (Pap, "relatorio da pap", "Relatório da PAP", "O relatório final da Prova de Aptidão Profissional."),
            (Pap, "relatorio pap", "Relatório da PAP", "O relatório final da Prova de Aptidão Profissional."),
            (Pap, "componente de gestao", "Componente de gestão", "A parte de gestão da PAP: a empresa, o mercado e as contas."),
            (Pap, "resultados do questionario", "Resultados do questionário", "O que responderam as pessoas a quem perguntámos pelos autocarros."),
            (Pap, "cronograma", "Cronograma da PAP", "O calendário de trabalho da equipa."),
            (Pap, "anteprojeto", "Minuta do anteprojeto", "O anteprojeto entregue no início da PAP."),
        };

        // A primeira extensão da lista ganha quando o mesmo documento existe em vários formatos.
        private static readonly string[] Extensoes = { ".pdf", ".docx", ".xlsx", ".doc", ".odt", ".xls", ".ods" };

        private static string Normalizar(string s) => TextSearch.Normalize((s ?? "").Replace('_', ' ').Replace('-', ' '));

        /// <summary>Dados pessoais ou de outras pessoas: nunca se mostram, mesmo com um nome conhecido.</summary>
        public static bool Ignorar(string caminhoRelativo)
        {
            var partes = (caminhoRelativo ?? "").Split('/', '\\').Where(p => p.Length > 0).ToArray();
            if (partes.Length == 0) return true;
            if (partes.Take(partes.Length - 1).Any(p => Normalizar(p) == "individual")) return true;
            var nome = Normalizar(Path.GetFileNameWithoutExtension(partes[partes.Length - 1]));
            return nome.StartsWith("documentacao pap 1") || nome.StartsWith("gmail") || nome.StartsWith("mapa de ferias");
        }

        /// <summary>Os documentos conhecidos da pasta (e subpastas, até 4 níveis). Pasta vazia, nula ou inexistente: lista vazia.</summary>
        public static List<DocPrivado> Procurar(string pasta)
        {
            var achados = new List<(int Ordem, DocPrivado Doc, int Rank, DateTime Data)>();
            if (string.IsNullOrWhiteSpace(pasta)) return new List<DocPrivado>();
            string raiz;
            try
            {
                raiz = Path.GetFullPath(pasta).TrimEnd(Path.DirectorySeparatorChar);
                if (!Directory.Exists(raiz)) return new List<DocPrivado>();
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException || e is UnauthorizedAccessException)
            {
                return new List<DocPrivado>();
            }

            foreach (var f in Ficheiros(raiz, 0))
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                int rank = Array.IndexOf(Extensoes, ext);
                if (rank < 0) continue;
                var rel = f.Substring(raiz.Length).TrimStart(Path.DirectorySeparatorChar);
                if (Ignorar(rel)) continue;
                var nome = Normalizar(Path.GetFileNameWithoutExtension(f));
                int ordem = Array.FindIndex(Conhecidos, k => nome.Contains(k.Chave));
                if (ordem < 0) continue;
                DateTime data;
                try { data = File.GetLastWriteTimeUtc(f); } catch (Exception) { data = DateTime.MinValue; }
                var k2 = Conhecidos[ordem];
                achados.Add((ordem, new DocPrivado { Seccao = k2.Seccao, Titulo = k2.Titulo, Descricao = k2.Descricao, Caminho = f, Extensao = ext }, rank, data));
            }

            return achados.GroupBy(a => a.Doc.Titulo).OrderBy(g => g.Min(a => a.Ordem))
                .Select(g => g.OrderBy(a => a.Rank).ThenByDescending(a => a.Data).First().Doc)
                .ToList();
        }

        private static IEnumerable<string> Ficheiros(string pasta, int nivel)
        {
            string[] ficheiros, pastas;
            try
            {
                ficheiros = Directory.GetFiles(pasta);
                pastas = nivel < Profundidade ? Directory.GetDirectories(pasta) : new string[0];
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException)
            {
                yield break;
            }
            foreach (var f in ficheiros) yield return f;
            foreach (var p in pastas)
                foreach (var f in Ficheiros(p, nivel + 1))
                    yield return f;
        }
    }
}

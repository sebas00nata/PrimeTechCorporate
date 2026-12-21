using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    /// <summary>
    /// Os documentos privados que a apresentação pode mostrar dentro do Hub. A apresentação está publicada na internet,
    /// por isso não os traz: pede-os ao Hub, que os lê da pasta privada deste PC.
    /// Só entram os PDF da subpasta "Documentos da apresentação", com nomes fixos: assim nunca vai parar ao projetor
    /// um documento com dados pessoais que esteja ao lado (NIF, moradas, conta bancária).
    /// </summary>
    public static class DocumentosApresentacao
    {
        public const string Pasta = "Documentos da apresentação";

        /// <summary>A chave que a apresentação usa (data-docs nos slides) e o nome do ficheiro.</summary>
        private static readonly (string Chave, string Ficheiro)[] Conhecidos =
        {
            ("plano", "Plano de Negócios.pdf"),
            ("projecoes", "Projeções Financeiras.pdf"),
            ("orcamentacao", "Orçamentação.pdf"),
            ("cronograma", "Cronograma da PAP.pdf"),
            ("relatorio", "Relatório da PAP.pdf"),
            ("questionario", "Resultados do questionário.pdf"),
        };

        /// <summary>Os que existem: chave → caminho. A pasta escolhida pode ser a privada ou a própria "Documentos da apresentação".</summary>
        public static Dictionary<string, string> Procurar(string pastaPrivada)
        {
            var achados = new Dictionary<string, string>();
            // Pastas de rede ficam de fora, como no leitor (que também não as abre).
            if (string.IsNullOrWhiteSpace(pastaPrivada) || pastaPrivada.StartsWith(@"\\") || pastaPrivada.StartsWith("//")) return achados;
            try
            {
                var raiz = Path.GetFullPath(pastaPrivada).TrimEnd('\\', '/');
                var pasta = Path.GetFileName(raiz).Equals(Pasta, StringComparison.OrdinalIgnoreCase) ? raiz : Path.Combine(raiz, Pasta);
                foreach (var (chave, ficheiro) in Conhecidos)
                {
                    var f = Path.Combine(pasta, ficheiro);
                    if (File.Exists(f)) achados[chave] = f;
                }
            }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (IOException) { }
            return achados;
        }

        /// <summary>Só a apresentação do repositório pode pedir os documentos (as outras páginas abertas no leitor não).</summary>
        public static bool EApresentacao(string raiz, string uri)
        {
            if (string.IsNullOrWhiteSpace(raiz) || !Uri.TryCreate(uri, UriKind.Absolute, out var u) || !u.IsFile || u.IsUnc) return false;
            try
            {
                var esperado = Path.GetFullPath(Path.Combine(raiz, "documentacao", "apresentacao", "index.html"));
                return string.Equals(Path.GetFullPath(u.LocalPath), esperado, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
        }

        /// <summary>A resposta à página: {"tipo":"documentos","docs":{"plano":"file:///…"}}.</summary>
        public static string Resposta(IDictionary<string, string> docs) =>
            new JavaScriptSerializer().Serialize(new Dictionary<string, object>
            {
                ["tipo"] = "documentos",
                ["docs"] = docs.ToDictionary(d => d.Key, d => (object)new Uri(d.Value).AbsoluteUri),
            });
    }
}

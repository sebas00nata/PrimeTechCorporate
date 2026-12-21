using System;
using System.IO;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class DocumentosApresentacaoTests : IDisposable
    {
        private readonly string _tmp = Path.Combine(Path.GetTempPath(), "hub-apr-" + Guid.NewGuid().ToString("N"));

        public DocumentosApresentacaoTests() => Directory.CreateDirectory(_tmp);
        public void Dispose() => Directory.Delete(_tmp, true);

        private string Criar(params string[] partes)
        {
            var f = Path.Combine(_tmp, Path.Combine(partes));
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            File.WriteAllText(f, "x");
            return f;
        }

        [Fact]
        public void Procurar_encontra_os_pdf_com_o_nome_combinado()
        {
            var plano = Criar("Documentos da apresentação", "Plano de Negócios.pdf");
            Criar("Documentos da apresentação", "Projeções Financeiras.pdf");

            var docs = DocumentosApresentacao.Procurar(_tmp);

            Assert.Equal(2, docs.Count);
            Assert.Equal(plano, docs["plano"]);
            Assert.True(docs.ContainsKey("projecoes"));
        }

        [Fact]
        public void Procurar_aceita_que_se_escolha_a_propria_pasta()
        {
            Criar("Documentos da apresentação", "Cronograma da PAP.pdf");

            var docs = DocumentosApresentacao.Procurar(Path.Combine(_tmp, "Documentos da apresentação"));

            Assert.Equal(new[] { "cronograma" }, docs.Keys);
        }

        [Fact]
        public void Procurar_nunca_mostra_ficheiros_fora_da_pasta_da_apresentacao()
        {
            // A componente de gestão tem NIF e moradas: não pode ir parar ao projetor.
            Criar("Componente de gestão - PrimeTech Corporate.pdf");
            Criar("Plano de Negócios.pdf");
            Criar("Documentos da apresentação", "Componente de gestão.pdf");
            Criar("Documentos da apresentação", "Relatório da PAP.docx");

            Assert.Empty(DocumentosApresentacao.Procurar(_tmp));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(@"C:\nao\existe\mesmo")]
        [InlineData(@"\\servidor\partilha")]
        public void Procurar_sem_pasta_devolve_vazio(string pasta) => Assert.Empty(DocumentosApresentacao.Procurar(pasta));

        [Fact]
        public void So_a_apresentacao_do_repositorio_recebe_os_documentos()
        {
            string Uri(params string[] p) => new Uri(Path.Combine(_tmp, Path.Combine(p))).AbsoluteUri;

            Assert.True(DocumentosApresentacao.EApresentacao(_tmp, Uri("documentacao", "apresentacao", "index.html")));
            Assert.True(DocumentosApresentacao.EApresentacao(_tmp, Uri("documentacao", "apresentacao", "index.html") + "#20"));
            Assert.False(DocumentosApresentacao.EApresentacao(_tmp, Uri("documentacao", "apresentacao", "guiao-do-grupo.html")));
            Assert.False(DocumentosApresentacao.EApresentacao(_tmp, Uri("outra", "documentacao", "apresentacao", "index.html")));
            Assert.False(DocumentosApresentacao.EApresentacao(_tmp, "https://exemplo.pt/documentacao/apresentacao/index.html"));
            Assert.False(DocumentosApresentacao.EApresentacao(_tmp, "about:blank"));
            Assert.False(DocumentosApresentacao.EApresentacao(null, Uri("documentacao", "apresentacao", "index.html")));
            Assert.False(DocumentosApresentacao.EApresentacao(_tmp, null));
        }

        [Fact]
        public void Resposta_leva_os_enderecos_dos_ficheiros()
        {
            Criar("Documentos da apresentação", "Orçamentação.pdf");

            var json = DocumentosApresentacao.Resposta(DocumentosApresentacao.Procurar(_tmp));

            Assert.StartsWith("{\"tipo\":\"documentos\",\"docs\":{\"orcamentacao\":\"file:///", json);
            Assert.DoesNotContain(" ", json);
        }

        [Fact]
        public void Resposta_sem_documentos_e_valida() =>
            Assert.Equal("{\"tipo\":\"documentos\",\"docs\":{}}", DocumentosApresentacao.Resposta(DocumentosApresentacao.Procurar(null)));
    }
}

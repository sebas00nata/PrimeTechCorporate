using System;
using System.IO;
using System.Linq;
using PrimeTechHub.Core;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class DocumentosPrivadosTests : IDisposable
    {
        private readonly string _tmp = Path.Combine(Path.GetTempPath(), "hub-priv-" + Guid.NewGuid().ToString("N"));

        public DocumentosPrivadosTests() => Directory.CreateDirectory(_tmp);
        public void Dispose() => Directory.Delete(_tmp, true);

        private void Criar(string relativo)
        {
            var f = Path.Combine(_tmp, relativo.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            File.WriteAllText(f, "x");
        }

        [Fact]
        public void Procurar_encontra_os_documentos_conhecidos_e_prefere_o_pdf()
        {
            Criar("Plano de Negócios - BussTrack.pdf");
            Criar("words/Plano de Negócios - BussTrack.docx");
            Criar("documentos/empresa/Projeções Financeiras2 - BussTrack.xlsx");
            Criar("Componente de gestão - PrimeTech.pdf");
            Criar("documentos/empresa/Mod.PF.47.v3_Relatorio_PAP_PRIMETECH.docx");
            Criar("Aleatorio.pdf");

            var docs = DocumentosPrivados.Procurar(_tmp);

            Assert.Equal(4, docs.Count);
            var plano = docs.Single(d => d.Titulo == "Plano de negócios");
            Assert.Equal(".pdf", plano.Extensao);
            Assert.True(File.Exists(plano.Caminho));
            Assert.DoesNotContain(docs, d => d.Caminho.EndsWith("Aleatorio.pdf"));
            Assert.Contains(docs, d => d.Titulo == "Projeções financeiras");
            Assert.Contains(docs, d => d.Titulo == "Componente de gestão");
            Assert.Contains(docs, d => d.Titulo == "Relatório da PAP");
        }

        [Fact]
        public void Apresentacao_do_plano_nao_se_confunde_com_o_plano()
        {
            Criar("Apresentacao_Plano_Negocios_Transportes.pdf");
            Criar("Plano de Negócios.docx");

            var docs = DocumentosPrivados.Procurar(_tmp);

            Assert.Equal(2, docs.Count);
            Assert.Contains(docs, d => d.Titulo == "Apresentação do plano de negócios" && d.Extensao == ".pdf");
            Assert.Contains(docs, d => d.Titulo == "Plano de negócios" && d.Extensao == ".docx");
        }

        [Fact]
        public void Cada_documento_diz_em_que_seccao_fica()
        {
            foreach (var f in new[] { "Plano de Negócios.pdf", "Projeções Financeiras.pdf", "Orçamentação.pdf", "Relatorio_PAP.pdf", "Componente de gestão.pdf", "Cronograma.xlsx", "Anteprojeto.docx" }) Criar(f);

            var s = DocumentosPrivados.Procurar(_tmp).GroupBy(d => d.Seccao).Select(g => g.Key + ": " + string.Join(", ", g.Select(d => d.Titulo)));

            Assert.Equal(new[]
            {
                "Negócio: Plano de negócios, Projeções financeiras, Exercício de orçamentação",
                "Trabalho da PAP: Relatório da PAP, Componente de gestão, Cronograma da PAP, Minuta do anteprojeto",
            }, s);
        }

        [Fact]
        public void Conhece_os_nomes_da_pasta_da_apresentacao_sem_repetir_documentos()
        {
            Criar("Documentos da apresentação/Relatório da PAP.pdf");
            Criar("words/Mod.PF.47.v3_Relatorio_PAP_PRIMETECH.docx");
            Criar("Documentos da apresentação/Resultados do questionário.pdf");

            var docs = DocumentosPrivados.Procurar(_tmp);

            Assert.Equal(new[] { "Relatório da PAP", "Resultados do questionário" }, docs.Select(d => d.Titulo));
            Assert.Equal(".pdf", docs[0].Extensao);
            Assert.All(docs, d => Assert.Equal("Trabalho da PAP", d.Seccao));
        }

        [Fact]
        public void Procurar_ignora_dados_pessoais()
        {
            Criar("documentos/individual/sebas/RNPC_Mod1 pap sebas 2.pdf");
            Criar("documentos/individual/david/Plano de Negócios.pdf");
            Criar("documentos/empresa/Documentacao_PAP_1_corrigido.odt");
            Criar("documentos/empresa/Gmail empresa.txt");
            Criar("documentos/empresa/Mapa de Ferias - Geral Sagui.xlsx");

            Assert.Empty(DocumentosPrivados.Procurar(_tmp));
            Assert.True(DocumentosPrivados.Ignorar("documentos/Individual/x.pdf"));
            Assert.True(DocumentosPrivados.Ignorar("Documentacao_PAP_1_corrigido (2).pdf"));
            Assert.False(DocumentosPrivados.Ignorar("words/Projeto PAP.odt"));
        }

        [Fact]
        public void Procurar_pasta_que_nao_existe_devolve_vazio()
        {
            Assert.Empty(DocumentosPrivados.Procurar(Path.Combine(_tmp, "nao-existe")));
            Assert.Empty(DocumentosPrivados.Procurar(null));
            Assert.Empty(DocumentosPrivados.Procurar(""));
        }

        [Fact]
        public void Procurar_para_aos_quatro_niveis()
        {
            Criar("a/b/c/d/Cronograma PAP.xlsx");
            Criar("a/b/c/d/e/f/Componente de gestão.pdf");

            var docs = DocumentosPrivados.Procurar(_tmp);

            Assert.Single(docs);
            Assert.Equal("Cronograma da PAP", docs[0].Titulo);
        }
    }

    public class SettingsPastaPrivadaTests : IDisposable
    {
        private readonly string _file = Path.Combine(Path.GetTempPath(), "hub-def-" + Guid.NewGuid().ToString("N") + ".txt");
        public void Dispose() { if (File.Exists(_file)) File.Delete(_file); }

        [Fact]
        public void Settings_guarda_e_le_a_pasta_privada()
        {
            Assert.Null(Settings.Load(_file).PastaPrivada);
            new Settings { PastaPrivada = @"C:\Equipa\OneDrive da PAP" }.Save(_file);
            Assert.Equal(@"C:\Equipa\OneDrive da PAP", Settings.Load(_file).PastaPrivada);
            new Settings { PastaPrivada = null }.Save(_file);
            Assert.Null(Settings.Load(_file).PastaPrivada);
        }
    }
}

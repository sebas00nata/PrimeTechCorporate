using PrimeTechHub.Core;

namespace PrimeTechHub
{
    /// <summary>
    /// A conversa entre o Hub e a apresentação aberta no leitor: a página pede os documentos que os slides citam
    /// e avisa quando tem um aberto por cima do slide, para o Esc fechar primeiro o documento.
    /// </summary>
    public partial class MainWindow
    {
        private bool _documentoNoSlide;

        private void LigarApresentacao() => _viewer.MensagemRecebida += (uri, texto) =>
        {
            if (!DocumentosApresentacao.EApresentacao(_repo?.Root, uri)) return;
            switch (texto)
            {
                case "documentos?":
                    _documentoNoSlide = false; // página acabada de abrir (ou recarregada)
                    _viewer.EnviarMensagem(DocumentosApresentacao.Resposta(DocumentosApresentacao.Procurar(PastaPrivadaAtual)));
                    break;
                case "documento:aberto": _documentoNoSlide = true; break;
                case "documento:fechado": _documentoNoSlide = false; break;
                // Com o ecrã inteiro do próprio leitor, o Esc saía sempre dele, mesmo só para fechar um documento.
                case "ecra-inteiro": AplicarEcraInteiro(!_ecraInteiro); break;
            }
        };

        /// <summary>Esc com um documento aberto por cima do slide: volta ao slide, sem sair do ecrã inteiro nem da apresentação.</summary>
        private bool VoltarAoSlide()
        {
            if (!_documentoNoSlide) return false;
            _viewer.EnviarMensagem("{\"tipo\":\"voltar\"}");
            return true;
        }
    }
}

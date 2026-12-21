using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// Os vídeos do Início (hub/videos): a abertura toca uma vez por cada vez que se abre o Hub, e um botão toca
    /// a apresentação do BussTrack no mesmo sítio. A peça é uma só: quando o Início se redesenha, muda-se de lugar sem parar.
    /// </summary>
    public partial class MainWindow
    {
        // O arranque do Hub (o «P» que se desenha) acaba antes disto.
        private static readonly TimeSpan EsperaDaAbertura = TimeSpan.FromMilliseconds(900);

        // Num duplo clique, o segundo clique já cai em «Parar»: nos primeiros instantes não conta.
        private static readonly TimeSpan DuploClique = TimeSpan.FromMilliseconds(600);

        private Grid _videoCaixa;

        /// <summary>O lugar à direita na faixa de cima do Início (ver MainWindow.Vistas.cs).</summary>
        partial void PorVideoNoInicio(ContentControl lugar) => lugar.Content = VideoInicio();

        /// <summary>A peça do vídeo para o Início, ou null se esta cópia do projeto não tiver os vídeos.</summary>
        private FrameworkElement VideoInicio()
        {
            if (_videoCaixa == null && (_videoCaixa = CriarVideoInicio()) == null) return null;
            if (_videoCaixa.Parent is ContentControl antigo) antigo.Content = null;
            double largura = Math.Max(280, Math.Min(440, ActualWidth * 0.28));
            _videoCaixa.Width = largura;
            _videoCaixa.Height = largura * 9 / 16;
            return _videoCaixa;
        }

        private Grid CriarVideoInicio()
        {
            var abertura = VideoFicheiro.Procurar(_repo.Root, "abertura", "Logótipo da PrimeTech");
            var apresentacao = VideoFicheiro.Procurar(_repo.Root, "apresentacao",
                "Vídeo do BussTrack: os autocarros de Samora Correia e arredores, no telemóvel");
            if (!abertura.Existe) return null;

            var vista = new VideoVista();
            var botao = new Button
            {
                Style = (Style)FindResource("BotaoSecundario"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 12),
            };
            bool tocaApresentacao = false, viuApresentacao = false;
            var desdeOClique = new Stopwatch();
            void Acertar()
            {
                bool abre = vista.ATocar && !tocaApresentacao;
                botao.Visibility = apresentacao.Video == null || !apresentacao.Existe || abre ? Visibility.Collapsed : Visibility.Visible;
                botao.Content = vista.ATocar ? "Parar" : viuApresentacao ? "Ver outra vez" : "Ver o BussTrack em 30 segundos";
            }
            vista.Mudou += () =>
            {
                if (!vista.ATocar && tocaApresentacao) { tocaApresentacao = false; viuApresentacao |= vista.Abriu; }
                Acertar();
            };
            botao.Click += (s, e) =>
            {
                if (vista.ATocar) { if (desdeOClique.Elapsed > DuploClique) vista.Parar(); return; }
                desdeOClique.Restart();
                tocaApresentacao = true;
                vista.Tocar(apresentacao, aPedido: true);
                if (!vista.ATocar) tocaApresentacao = false; // não abriu: o botão continua a oferecê-lo
            };

            // Um documento abre por cima do Início sem o esconder: o vídeo não fica a tocar tapado.
            Visualizador.IsVisibleChanged += (s, e) => { if (Visualizador.IsVisible) vista.Parar(); };

            if (Anim.Ligadas && abertura.Video != null)
            {
                botao.Visibility = Visibility.Collapsed;
                var espera = new DispatcherTimer { Interval = EsperaDaAbertura };
                espera.Tick += (s, e) =>
                {
                    espera.Stop();
                    // Se entretanto se abriu outra página, já não vale a pena: fica o logótipo parado.
                    if (vista.IsVisible && !LeitorAberto) vista.Tocar(abertura); else vista.MostrarImagem(abertura);
                    Acertar();
                };
                espera.Start();
            }
            else { vista.MostrarImagem(abertura); Acertar(); }

            return new Grid { Children = { vista, botao } };
        }
    }
}

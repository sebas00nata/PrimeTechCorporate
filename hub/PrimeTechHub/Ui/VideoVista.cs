using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Toca um vídeo uma vez, sem som, e fica parado na imagem do último fotograma.
    /// O MediaElement só existe enquanto toca: parado, a peça é uma imagem e não gasta processador.
    /// Se o vídeo faltar ou falhar, ou se a página sair do ecrã, fica a imagem.
    /// </summary>
    internal sealed class VideoVista : Grid
    {
        private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(6);

        private readonly Image _imagem = new Image { Stretch = Stretch.UniformToFill };
        private VideoFicheiro _atual;
        private MediaElement _video;
        private DispatcherTimer _espera;

        public VideoVista()
        {
            // A cor de fundo dos vídeos: enquanto o vídeo abre, não se vê um buraco.
            Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x12, 0x20));
            Children.Add(_imagem);
            SizeChanged += (s, e) => Clip = new RectangleGeometry(new Rect(e.NewSize), 12, 12);
            // Ao mudar de lugar (o Início redesenha-se), a peça sai e volta ao ecrã no mesmo instante: só para se continuar fora.
            IsVisibleChanged += (s, e) =>
            {
                if (!IsVisible && ATocar) Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { if (!IsVisible) Parar(); }));
            };
        }

        /// <summary>O vídeo está aberto (a tocar ou quase a começar).</summary>
        public bool ATocar => _video != null;

        /// <summary>O último vídeo pedido chegou a abrir (falso se o ficheiro estiver estragado).</summary>
        public bool Abriu { get; private set; }

        /// <summary>O vídeo começou ou parou.</summary>
        public event Action Mudou;

        /// <summary>Fica parado na imagem deste vídeo.</summary>
        public void MostrarImagem(VideoFicheiro v)
        {
            bool tocava = Fechar();
            _atual = v;
            _imagem.Source = Ler(v.Imagem) ?? _imagem.Source;
            AutomationProperties.SetName(_imagem, v.Descricao ?? "");
            if (tocava) Mudou?.Invoke();
        }

        /// <summary>
        /// Toca uma vez. Com as animações do Windows desligadas mostra só a imagem,
        /// a não ser que a pessoa o tenha pedido (<paramref name="aPedido"/>).
        /// </summary>
        public void Tocar(VideoFicheiro v, bool aPedido = false)
        {
            if (v.Video == null || (!aPedido && !Anim.Ligadas)) { MostrarImagem(v); return; }
            Fechar();
            Abriu = false;
            _atual = v;
            // A pedido, a imagem que lá está fica até o vídeo abrir; sozinho, começa do fundo liso.
            if (!aPedido) _imagem.Source = null;
            AutomationProperties.SetName(_imagem, v.Descricao ?? "");
            try
            {
                var video = new MediaElement
                {
                    LoadedBehavior = MediaState.Manual,
                    UnloadedBehavior = MediaState.Manual,
                    IsMuted = true,
                    Stretch = Stretch.UniformToFill,
                    Opacity = 0,
                };
                video.MediaOpened += (s, e) => { if (video != _video) return; PararEspera(); Abriu = true; video.Opacity = 1; };
                video.MediaEnded += (s, e) => { if (video == _video) Parar(); };
                video.MediaFailed += (s, e) => { if (video == _video) Parar(); };
                _video = video;
                Children.Add(video);
                video.Source = new Uri(v.Video);
                video.Play();
            }
            catch (Exception) // Windows sem leitor multimédia (edições N): fica a imagem
            {
                MostrarImagem(v);
                return;
            }
            // Um vídeo que não abre nem dá erro não pode deixar o lugar vazio.
            _espera = new DispatcherTimer { Interval = EsperaMaxima };
            _espera.Tick += (s, e) => Parar();
            _espera.Start();
            Mudou?.Invoke();
        }

        /// <summary>Fecha o vídeo e deixa a imagem do fim.</summary>
        public void Parar()
        {
            if (ATocar) MostrarImagem(_atual);
        }

        private bool Fechar()
        {
            PararEspera();
            if (_video == null) return false;
            var video = _video;
            _video = null;
            Children.Remove(video);
            video.Close(); // larga o ficheiro e a memória
            return true;
        }

        private void PararEspera()
        {
            _espera?.Stop();
            _espera = null;
        }

        private static ImageSource Ler(string caminho)
        {
            if (caminho == null) return null;
            try
            {
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad; // não prende o ficheiro
                b.DecodePixelWidth = 960;
                b.UriSource = new Uri(caminho);
                b.EndInit();
                b.Freeze();
                return b;
            }
            catch (Exception e) when (e is IOException || e is NotSupportedException || e is UnauthorizedAccessException || e is System.Runtime.InteropServices.COMException) { return null; }
        }
    }
}

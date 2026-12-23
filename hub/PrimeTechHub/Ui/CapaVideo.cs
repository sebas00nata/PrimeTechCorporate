using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// A capa de um vídeo: uma imagem parada com os cantos redondos, que ocupa a largura que lhe derem.
    /// Lê-se noutra linha de execução e só no tamanho em que se vê, para a página abrir logo e gastar pouca memória.
    /// </summary>
    internal sealed class CapaVideo : Border
    {
        // Um redesenho da página volta a pedir as mesmas capas: se ainda andarem na memória, aparecem logo.
        private static readonly Dictionary<string, WeakReference<ImageSource>> Lidas = new Dictionary<string, WeakReference<ImageSource>>();

        private readonly string _caminho;
        private readonly double _proporcao;
        private bool _pedida;

        /// <param name="proporcao">Largura a dividir pela altura (9/16 ao alto, 16/9 deitada).</param>
        public CapaVideo(string caminho, double proporcao)
        {
            _caminho = caminho;
            _proporcao = proporcao;
            CornerRadius = new CornerRadius(8);
            Background = (Brush)Application.Current.Resources["FundoAlto"];
            SizeChanged += (s, e) => { if (!_pedida && e.NewSize.Width > 0) { _pedida = true; Ler(e.NewSize.Width); } };
        }

        protected override Size MeasureOverride(Size c) => new Size(c.Width, c.Width / _proporcao);

        private async void Ler(double largura)
        {
            int pixels = (int)Math.Ceiling(largura * VisualTreeHelper.GetDpi(this).DpiScaleX);
            string chave = _caminho + "|" + pixels;
            if (!Lidas.TryGetValue(chave, out var r) || !r.TryGetTarget(out var imagem))
            {
                imagem = await Task.Run(() => Abrir(_caminho, pixels));
                if (imagem == null) return; // ficheiro estragado: fica o fundo liso, e o nome do vídeo por baixo
                Lidas[chave] = new WeakReference<ImageSource>(imagem);
            }
            Background = new ImageBrush(imagem) { Stretch = Stretch.UniformToFill };
        }

        public static ImageSource Abrir(string caminho, int pixels)
        {
            try
            {
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad; // não prende o ficheiro
                b.DecodePixelWidth = pixels;
                b.UriSource = new Uri(caminho);
                b.EndInit();
                b.Freeze();
                return b;
            }
            catch (Exception e) when (e is System.IO.IOException || e is NotSupportedException || e is UnauthorizedAccessException
                                      || e is System.Runtime.InteropServices.COMException || e is ArgumentException) { return null; }
        }
    }
}

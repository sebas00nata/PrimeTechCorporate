using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PrimeTechHub.Ui
{
    /// <summary>Fotografias do projeto (ecrãs da app, páginas dos sites), lidas noutra linha de execução e já no tamanho em que se veem.</summary>
    internal static class Imagens
    {
        /// <summary>O caminho da imagem nesta cópia do projeto, ou null se não a tiver.</summary>
        public static string Caminho(string raiz, string nome)
        {
            var c = Path.Combine(raiz, "hub", "videos", "public", nome.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(c) ? c : null;
        }

        /// <param name="largura">Em pontos do ecrã.</param>
        public static async void Por(Image onde, string caminho, int largura)
        {
            var b = await Task.Run(() => Ler(caminho, largura));
            if (b == null) return;
            onde.Source = b;
            Anim.Entrar(onde, 0, 0, 180);
        }

        private static ImageSource Ler(string caminho, int largura)
        {
            try
            {
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad; // não prende o ficheiro
                b.DecodePixelWidth = largura;
                b.UriSource = new Uri(caminho);
                b.EndInit();
                b.Freeze();
                return b;
            }
            catch (Exception e) when (e is IOException || e is NotSupportedException || e is UnauthorizedAccessException || e is System.Runtime.InteropServices.COMException) { return null; }
        }
    }
}

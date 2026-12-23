using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PrimeTechHub.Mapa;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// O arranque: o «P» pinta-se como uma estrada, a câmara mostra-o pousado no mapa e sobe até à região do Início (Mapa/Abertura.cs).
    /// Onde não há viagens (PC fraco), o «P» voa para o seu lugar na barra lateral, enquanto o Início entra.
    /// Corre por cima do Hub já construído (nada espera por ele) e um clique ou uma tecla saltam-no.
    /// </summary>
    public partial class MainWindow
    {
        private bool _entradaPorComecar = true, _entradaSaltada, _aberturaNoMapa, _janelaDaAbertura, _faltaPorMostrar;

        /// <summary>Ainda se está a ver o arranque por cima do Hub.</summary>
        private bool EntradaPorCima => Entrada.Visibility == Visibility.Visible && Entrada.IsHitTestVisible;

        /// <summary>Começa quando o Início já está construído por baixo.</summary>
        private void ComecarEntrada()
        {
            if (!_entradaPorComecar) return;
            _entradaPorComecar = false;
            if (_entradaSaltada || !Anim.Ligadas) { AcabarEntrada(); AcordarPagina(false, 0); return; }
            Anim.Para(EntradaP, MarcaP.ProgressoProperty, 1, 480, 0, PassarAoHub);
        }

        private void PassarAoHub()
        {
            if (!EntradaPorCima) return; // saltou-se entretanto
            if (AbrirPeloMapa()) return;
            Entrada.IsHitTestVisible = false;
            Entrada.Background = null;
            EntradaCartao.Background = EntradaCartao.BorderBrush = null;
            Anim.Para(EntradaTextos, OpacityProperty, 0, 90);

            // Do meio do ecrã até ao logótipo da barra lateral.
            var de = EntradaCaixa.TransformToAncestor(this).TransformBounds(new Rect(EntradaCaixa.RenderSize));
            var ate = MarcaCaixa.TransformToAncestor(this).TransformBounds(new Rect(MarcaCaixa.RenderSize));
            var escala = new ScaleTransform(1, 1);
            var anda = new TranslateTransform();
            EntradaCaixa.RenderTransform = new TransformGroup { Children = { escala, anda } };
            MarcaCaixa.Opacity = 0;
            Anim.Para(escala, ScaleTransform.ScaleXProperty, ate.Width / de.Width, 340);
            Anim.Para(escala, ScaleTransform.ScaleYProperty, ate.Height / de.Height, 340);
            Anim.Para(anda, TranslateTransform.XProperty, ate.X - de.X, 340);
            Anim.Para(anda, TranslateTransform.YProperty, ate.Y - de.Y, 340, 0, AcabarEntrada);

            if (Vista.Child is FrameworkElement vista) EntrarPagina(vista, 1, 40);
            AcordarPagina(true, 420);
        }

        /// <summary>Do «P» até à região, por cima da janela toda. Falso se não puder ser.</summary>
        private bool AbrirPeloMapa()
        {
            if (_cena == null || !PodeViajar || _separador != "inicio" || !MapaAVista || LeitorAberto) return false;
            var raiz = (FrameworkElement)Content;
            var dpi = VisualTreeHelper.GetDpi(this);
            int largura = (int)Math.Round(raiz.ActualWidth * dpi.DpiScaleX), altura = (int)Math.Round(raiz.ActualHeight * dpi.DpiScaleY);
            var zona = ZonaDoMapa();
            if (largura < 50 || altura < 50 || zona.IsEmpty) return false;
            var p = EntradaP.TransformToAncestor(raiz).TransformBounds(new Rect(EntradaP.RenderSize));
            var regiao = Abertura.NaImagemToda(AoLado(Paginas.Regiao(_mapa, true)), zona.X, zona.Y, zona.Width, zona.Height, largura, altura);
            var abertura = new Abertura(_mapa, regiao, (p.X + p.Width / 2) / raiz.ActualWidth, (p.Y + p.Height / 2) / raiz.ActualHeight, p.Width * dpi.DpiScaleX, altura);
            var naEstrada = new Extras();
            PorNaEstrada(naEstrada);
            var passeio = _passeio = new Passeio
            {
                Duracao = Abertura.Duracao,
                Em = (t, extras) =>
                {
                    foreach (var a in naEstrada.Autocarros) extras.Autocarros.Add(new AutocarroNoMapa { X = a.X, Y = a.Y, Selo = a.Selo, Apagado = 1 - Trajeto.Suave((t - 0.6) / 0.25) });
                    return abertura.Em(t, extras);
                },
            };
            if (!_viagem.Comecar(new WindowInteropHelper(this).Handle, 0, 0, largura, altura, passeio, true)) return false;
            _aberturaNoMapa = _janelaDaAbertura = true;
            _daqui = AoLado(Paginas.Regiao(_mapa, true));
            _entradaAte = DateTime.UtcNow.AddMilliseconds(Abertura.Duracao + 200);
            // A camada do arranque fica, transparente, só para o clique que salta.
            Entrada.Background = Brushes.Transparent;
            EntradaCartao.Visibility = Visibility.Hidden;
            _aoChegar = () => { AcabarEntrada(); AcordarPagina(true, 120); };
            // A meio, com o Início já desenhado por baixo, fotografa-se: a abertura acaba a fundir-se com ele.
            var espera = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(700) };
            espera.Tick += (s, e) => { espera.Stop(); if (_aberturaNoMapa && _fundo != null) passeio.Depois = FotografarHub(raiz, largura, altura, dpi); };
            espera.Start();
            return true;
        }

        private static int[] FotografarHub(FrameworkElement raiz, int largura, int altura, DpiScale dpi)
        {
            var b = new RenderTargetBitmap(largura, altura, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            b.Render(raiz);
            var pontos = new int[largura * altura];
            b.CopyPixels(pontos, largura * 4, 0);
            return pontos;
        }

        private void AcabarEntrada()
        {
            _aberturaNoMapa = false;
            if (Entrada.Visibility != Visibility.Visible) return;
            _entradaPorComecar = false;
            Entrada.Visibility = Visibility.Collapsed;
            if (_faltaPorMostrar) Dispatcher.BeginInvoke(new Action(UpdateFalta), DispatcherPriority.ContextIdle);
            MarcaCaixa.Opacity = 1;
        }

        /// <summary>Clique ou tecla: já não se vê a animação. Se os projetos ainda estão a ser lidos, salta quando estiverem prontos.</summary>
        private void SaltarEntrada()
        {
            _entradaSaltada = true;
            if (_entradaPorComecar) return;
            if (_aberturaNoMapa) { _aoChegar = null; _viagem.Esconder(); }
            AcabarEntrada();
            AcordarPagina(false, 0); // (no fim normal não: o autocarro ainda vai a caminho)
        }

        private void Entrada_MouseDown(object sender, MouseButtonEventArgs e) => SaltarEntrada();
    }
}

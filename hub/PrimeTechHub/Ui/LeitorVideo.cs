using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PrimeTechHub.Core;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// O leitor da aba Vídeos: ocupa a janela, toca com som e tem pausa, barra de tempo, anterior, seguinte e ecrã inteiro.
    /// O MediaElement só existe enquanto há um vídeo aberto. Os botões ficam por baixo do vídeo e nunca por cima:
    /// o fim de cada um tem um código QR para apontar o telemóvel.
    /// </summary>
    internal sealed class LeitorVideo : Grid
    {
        private enum Estado { Fechado, AAbrir, ATocar, EmPausa, Acabou, Falhou }

        private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(6), EsconderAoFimDe = TimeSpan.FromSeconds(2.5);

        private const double LarguraNaJanela = 1440;

        private readonly Border _topo, _controlos;
        private readonly Grid _palco = new Grid { Background = Brushes.Transparent }; // transparente, para se poder carregar em todo o lado
        private readonly Image _capa = new Image { Stretch = Stretch.Uniform };
        private readonly StackPanel _falha;
        private readonly TextBlock _nome, _frase, _tempo;
        private readonly Button _tocar, _anterior, _seguinte, _som, _cheio;
        private readonly Slider _barra;
        private readonly DispatcherTimer _relogio, _espera, _esconder;

        private IList<Video> _lista;
        private Video _atual;
        private MediaElement _video;
        private Estado _estado;
        private bool _semSom, _ecraInteiro, _acertar;
        private Point _rato;

        /// <summary>O leitor fechou-se: a página de trás pode voltar.</summary>
        public event Action Fechou;

        /// <summary>O Windows não conseguiu tocar o vídeo e a pessoa quer abri-lo noutro programa.</summary>
        public event Action<string> AbrirFora;

        public LeitorVideo()
        {
            var r = Application.Current.Resources;
            Background = (Brush)r["Fundo"];
            Focusable = true;
            FocusVisualStyle = null;
            Visibility = Visibility.Collapsed;
            KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetDirectionalNavigation(this, KeyboardNavigationMode.None);
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _nome = new TextBlock { FontSize = 22, FontWeight = FontWeights.SemiBold, FontFamily = (FontFamily)r["Titulos"], Foreground = Brushes.White };
            AutomationProperties.SetLiveSetting(_nome, AutomationLiveSetting.Polite);
            _frase = new TextBlock { FontSize = 14, Foreground = (Brush)r["TextoSuave"], Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var fechar = BotaoDeIcone("x", "Fechar o vídeo (Esc)", Fechar);
            DockPanel.SetDock(fechar, Dock.Right);
            _topo = new Border { Padding = new Thickness(28, 16, 12, 12), Child = new DockPanel { Children = { fechar, new StackPanel { Children = { _nome, _frase } } } } };

            _anterior = BotaoDeIcone("player-skip-back", "Vídeo anterior (seta para a esquerda)", () => Mudar(-1));
            _seguinte = BotaoDeIcone("player-skip-forward", "Vídeo seguinte (seta para a direita)", () => Mudar(1));
            _som = BotaoDeIcone("volume", "", () => { _semSom = !_semSom; if (_video != null) _video.IsMuted = _semSom; Acertar(); });
            _cheio = BotaoDeIcone("maximize", "", () => EcraInteiro(!_ecraInteiro));
            _tocar = new Button { Style = (Style)r["BotaoPrincipal"], Margin = new Thickness(8, 0, 8, 0), Padding = new Thickness(16, 10, 16, 10), MinWidth = 56 };
            _tocar.Click += (s, e) => { Alternar(); LargarRato(); };
            _barra = new Slider { Style = (Style)r["BarraTempo"], VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 16, 0), SmallChange = 2, LargeChange = 5, IsMoveToPointEnabled = true };
            AutomationProperties.SetName(_barra, "Posição no vídeo, em segundos");
            _barra.ValueChanged += (s, e) => { if (!_acertar) Saltar(e.NewValue); };
            _tempo = new TextBlock { FontSize = 14, Foreground = (Brush)r["Texto"], VerticalAlignment = VerticalAlignment.Center, MinWidth = 84, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 12, 0) };

            var linha = new Grid { MaxWidth = 1100 };
            for (int i = 0; i < 7; i++) linha.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 3 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
            var pecas = new FrameworkElement[] { _anterior, _tocar, _seguinte, _barra, _tempo, _som, _cheio };
            for (int i = 0; i < pecas.Length; i++) { SetColumn(pecas[i], i); linha.Children.Add(pecas[i]); }
            _controlos = new Border { Padding = new Thickness(20, 12, 20, 16), Child = linha };

            _falha = Falha(r);
            _palco.Children.Add(_capa);
            _palco.Children.Add(_falha);
            _palco.MouseLeftButtonDown += (s, e) =>
            {
                if (_estado == Estado.Falhou) return;
                Alternar();
                if (e.ClickCount == 2) EcraInteiro(!_ecraInteiro); // o segundo clique desfez a pausa do primeiro
                LargarRato();
            };
            SetRow(_palco, 1);
            SetRow(_controlos, 2);
            Children.Add(_palco);
            Children.Add(_topo);
            Children.Add(_controlos);

            _relogio = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(200) };
            _relogio.Tick += (s, e) => AcertarTempo();
            _espera = new DispatcherTimer { Interval = EsperaMaxima }; // um vídeo que não abre nem dá erro não pode deixar o leitor à espera
            _espera.Tick += (s, e) => Falhar();
            _esconder = new DispatcherTimer { Interval = EsconderAoFimDe };
            _esconder.Tick += (s, e) => Barras(false);
            MouseMove += (s, e) =>
            {
                var p = e.GetPosition(this);
                if (p == _rato) return; // o WPF também avisa quando é o desenho que muda, com o rato parado
                _rato = p;
                Barras(true);
            };
        }

        public bool Aberto => _estado != Estado.Fechado;

        /// <summary>Abre um vídeo e toca-o. <paramref name="lista"/>: por onde andam «anterior» e «seguinte».</summary>
        public void Abrir(IList<Video> lista, Video video)
        {
            bool estava = Aberto;
            _lista = lista;
            Visibility = Visibility.Visible;
            Carregar(video);
            if (!estava) Anim.Entrar(_palco, 0, 16, 200);
            Focar(_tocar);
        }

        public void Fechar()
        {
            if (!Aberto) return;
            Largar();
            _estado = Estado.Fechado;
            EcraInteiro(false);
            _capa.Source = null;
            Visibility = Visibility.Collapsed;
            Fechou?.Invoke();
        }

        /// <summary>Pára sem fechar (por exemplo, quando se minimiza o Hub).</summary>
        public void Pausar() { if (_estado == Estado.ATocar) Alternar(); }

        /// <summary>As teclas do leitor. Com ele aberto, mais nenhuma tecla chega à página de trás.</summary>
        public void Tecla(KeyEventArgs e)
        {
            if (_ecraInteiro) Barras(true);
            bool sozinha = Keyboard.Modifiers == ModifierKeys.None, naBarra = _barra.IsKeyboardFocusWithin;
            if (!sozinha) { e.Handled = (Keyboard.Modifiers & ModifierKeys.Control) != 0; return; }
            switch (e.Key)
            {
                case Key.Escape: if (_ecraInteiro) EcraInteiro(false); else Fechar(); break;
                case Key.Space:
                    if (Keyboard.FocusedElement is Button b && b != _tocar) return; // o espaço carrega no botão onde está o teclado
                    if (!e.IsRepeat) Alternar();
                    break;
                case Key.Left: if (naBarra) return; Mudar(-1); break;
                case Key.Right: if (naBarra) return; Mudar(1); break;
                case Key.F: EcraInteiro(!_ecraInteiro); break;
                case Key.M: _semSom = !_semSom; if (_video != null) _video.IsMuted = _semSom; Acertar(); break;
                default: return;
            }
            e.Handled = true;
        }

        // ---------- O vídeo ----------

        private void Carregar(Video v)
        {
            Largar();
            _atual = v;
            _estado = Estado.AAbrir;
            _capa.Source = CapaVideo.Abrir(v.CapaLarga ?? v.Capa, v.Horizontal ? 960 : 540);
            _nome.Text = v.Nome;
            _frase.Text = v.Frase;
            _acertar = true;
            _barra.Maximum = v.Segundos;
            _barra.Value = 0;
            _acertar = false;
            Acertar();
            AcertarTempo();
            try
            {
                var m = new MediaElement
                {
                    LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
                    ScrubbingEnabled = true, // em pausa, mexer na barra mostra logo a imagem
                    IsMuted = _semSom, Stretch = Stretch.Uniform, Opacity = 0,
                };
                m.SizeChanged += (s, e) => AcertarEscala(m);
                m.MediaOpened += (s, e) =>
                {
                    if (m != _video) return;
                    AcertarEscala(m);
                    _espera.Stop();
                    m.Opacity = 1;
                    _capa.Source = null;
                    if (m.NaturalDuration.HasTimeSpan) _barra.Maximum = m.NaturalDuration.TimeSpan.TotalSeconds;
                    if (_estado == Estado.AAbrir) _estado = Estado.ATocar;
                    _relogio.Start();
                    Acertar();
                };
                m.MediaEnded += (s, e) => { if (m == _video) Acabar(); };
                m.MediaFailed += (s, e) => { if (m == _video) Falhar(); };
                _video = m;
                _palco.Children.Insert(1, m);
                AcertarMedida();
                _espera.Start();
                m.Source = new Uri(v.Mp4);
                m.Play();
            }
            catch (Exception) { Falhar(); } // Windows sem leitor multimédia (edições N)
        }

        /// <summary>
        /// Esticar cada imagem é o que mais pesa (o Hub desenha por software). Fora do ecrã inteiro, o vídeo fica um pouco mais
        /// pequeno do que o espaço que tem, para continuar fluido.
        /// </summary>
        private void AcertarMedida()
        {
            double max = _ecraInteiro ? double.PositiveInfinity : LarguraNaJanela / VisualTreeHelper.GetDpi(this).DpiScaleX;
            _capa.MaxWidth = max;
            if (_video != null) _video.MaxWidth = max;
        }

        /// <summary>
        /// Se cada ponto do vídeo cai certo nos pontos do ecrã (um vídeo de 1080 num ecrã de 1080), não há nada para alisar:
        /// sem o filtro fica igual e gasta quase metade. Medido em ecrã inteiro: de 21 para 36 imagens por segundo.
        /// </summary>
        private static void AcertarEscala(MediaElement m)
        {
            if (m.NaturalVideoWidth == 0) return;
            double vezes = m.ActualWidth * VisualTreeHelper.GetDpi(m).DpiScaleX / m.NaturalVideoWidth;
            bool certo = vezes > 0.99 && Math.Abs(vezes - Math.Round(vezes)) < 0.001;
            RenderOptions.SetBitmapScalingMode(m, certo ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.Unspecified);
        }

        /// <summary>Fecha o vídeo e larga o ficheiro e a memória.</summary>
        private void Largar()
        {
            _relogio.Stop();
            _espera.Stop();
            if (_video == null) return;
            var m = _video;
            _video = null;
            _palco.Children.Remove(m);
            m.Close();
        }

        private void Alternar()
        {
            if (_video == null || _estado == Estado.AAbrir) return;
            if (_estado == Estado.ATocar) { _video.Pause(); _estado = Estado.EmPausa; _relogio.Stop(); AcertarTempo(); }
            else
            {
                if (_estado == Estado.Acabou) _video.Position = TimeSpan.Zero;
                _video.Play();
                _estado = Estado.ATocar;
                _relogio.Start();
            }
            Acertar();
        }

        private void Acabar()
        {
            _video.Pause(); // fica na última imagem, a do código QR
            _estado = Estado.Acabou;
            _relogio.Stop();
            _acertar = true;
            _barra.Value = _barra.Maximum;
            _acertar = false;
            Acertar();
            AcertarTempo();
        }

        private void Falhar()
        {
            Largar();
            _capa.Source = null;
            _estado = Estado.Falhou;
            Acertar();
        }

        private void Saltar(double segundos)
        {
            if (_video == null || _estado == Estado.AAbrir) return;
            _video.Position = TimeSpan.FromSeconds(segundos);
            if (_estado == Estado.Acabou) { _estado = Estado.EmPausa; Acertar(); }
            EscreverTempo(segundos);
        }

        private void Mudar(int passo)
        {
            var v = Videos.Vizinho(_lista, _atual, passo);
            if (v == null) return;
            Carregar(v);
            if (!IsKeyboardFocusWithin) Focar(_tocar); // o botão da ponta desligou-se e largou o teclado
        }

        // ---------- O que se vê ----------

        private void Acertar()
        {
            bool toca = _estado == Estado.ATocar || _estado == Estado.AAbrir;
            string nome = toca ? "Pausa" : _estado == Estado.Acabou ? "Ver outra vez" : "Tocar";
            var icone = new IconeVetor { Nome = toca ? "player-pause" : _estado == Estado.Acabou ? "refresh" : "player-play", Tamanho = 20 };
            _tocar.Content = _estado == Estado.Acabou
                ? new StackPanel { Orientation = Orientation.Horizontal, Children = { icone, new TextBlock { Text = nome, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center } } }
                : (object)icone;
            _tocar.ToolTip = nome + " (espaço)";
            AutomationProperties.SetName(_tocar, nome);
            _tocar.IsEnabled = _barra.IsEnabled = _estado != Estado.Falhou;
            _falha.Visibility = _estado == Estado.Falhou ? Visibility.Visible : Visibility.Collapsed;
            Ligar(_anterior, Videos.Vizinho(_lista, _atual, -1) != null);
            Ligar(_seguinte, Videos.Vizinho(_lista, _atual, 1) != null);
            Rotular(_som, _semSom ? "volume-off" : "volume", _semSom ? "Ligar o som (M)" : "Tirar o som (M)");
            Rotular(_cheio, _ecraInteiro ? "minimize" : "maximize", _ecraInteiro ? "Sair do ecrã inteiro (F)" : "Ecrã inteiro (F)");
            if (!toca) Barras(true); // parado, os botões ficam à vista
        }

        private void AcertarTempo()
        {
            double s = _estado == Estado.Acabou ? _barra.Maximum : _video?.Position.TotalSeconds ?? 0;
            if (_barra.IsMouseCaptureWithin) return; // a pessoa está a arrastar
            _acertar = true;
            _barra.Value = s;
            _acertar = false;
            EscreverTempo(s);
        }

        private void EscreverTempo(double s) => _tempo.Text = Videos.Tempo(s) + " / " + Videos.Tempo(_barra.Maximum + 0.05);

        /// <summary>Em ecrã inteiro, o vídeo ocupa tudo e as barras aparecem por cima quando se mexe no rato ou no teclado.</summary>
        private void EcraInteiro(bool sim)
        {
            if (_ecraInteiro == sim) return;
            _ecraInteiro = sim;
            SetRow(_palco, sim ? 0 : 1);
            SetRowSpan(_palco, sim ? 3 : 1);
            var fundo = sim ? new SolidColorBrush(Color.FromArgb(0xD9, 0x0B, 0x12, 0x20)) : null;
            _topo.Background = _controlos.Background = fundo;
            AcertarMedida();
            Barras(true);
            if (Aberto) Acertar();
        }

        private void Barras(bool sim)
        {
            _esconder.Stop();
            bool podeEsconder = _ecraInteiro && _estado == Estado.ATocar && !_topo.IsMouseOver && !_controlos.IsMouseOver;
            if (!sim && !podeEsconder) return;
            _topo.Visibility = _controlos.Visibility = sim ? Visibility.Visible : Visibility.Hidden;
            if (sim) ClearValue(CursorProperty); else { Cursor = Cursors.None; Focar(this); }
            if (sim && _ecraInteiro) _esconder.Start();
        }

        // ---------- Peças ----------

        private Button BotaoDeIcone(string icone, string dica, Action faz)
        {
            var b = new Button { Style = (Style)Application.Current.Resources["BotaoJanela"], Height = 44 };
            Rotular(b, icone, dica);
            b.Click += (s, e) => { faz(); LargarRato(); };
            return b;
        }

        private static void Rotular(Button b, string icone, string dica)
        {
            b.Tag = icone;
            b.ToolTip = dica;
            AutomationProperties.SetName(b, dica.Split('(')[0].Trim());
        }

        private static void Ligar(Button b, bool sim) { b.IsEnabled = sim; b.Opacity = sim ? 1 : 0.35; }

        /// <summary>Depois de carregar com o rato, o teclado volta ao leitor: assim o espaço é sempre pausa.</summary>
        private void LargarRato()
        {
            if (Aberto && InputManager.Current.MostRecentInputDevice is MouseDevice) Focar(this);
        }

        // Numa janela que não está à frente, pôr o foco trazia-a para a frente.
        private void Focar(UIElement el) { if (Window.GetWindow(this)?.IsActive == true) el.Focus(); }

        private StackPanel Falha(ResourceDictionary r)
        {
            var fora = new Button { Style = (Style)r["BotaoSecundario"], Content = "Abrir fora do Hub", Margin = new Thickness(0, 18, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
            fora.Click += (s, e) => AbrirFora?.Invoke(_atual.Mp4);
            var texto = new TextBlock { Text = "O Windows não conseguiu tocar este vídeo.", FontSize = 18, Foreground = (Brush)r["Texto"], TextAlignment = TextAlignment.Center };
            AutomationProperties.SetLiveSetting(texto, AutomationLiveSetting.Assertive);
            return new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Visibility = Visibility.Collapsed, Children = { texto, fora } };
        }
    }
}

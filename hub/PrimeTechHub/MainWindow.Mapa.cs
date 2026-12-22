using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PrimeTechHub.Core;
using PrimeTechHub.Mapa;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// O Hub acontece dentro do mapa verdadeiro das linhas: cada página é uma paragem da 901 e mudar de página é ir até lá.
    /// Parado, o mapa é só uma imagem por trás da página (MapaFundo); em movimento, é a Viagem (Ui/Viagem.cs), por cima dela.
    /// Num PC fraco ou sem animações não há viagens, mas o mapa está lá na mesma. Se o mapa falhar, o Hub fica com o fundo liso.
    /// </summary>
    public partial class MainWindow
    {
        private readonly Task<MapaDados> _mapaALer = Task.Run(() => LerMapa());
        private readonly Tela _tela = new Tela(Cena.Camadas);
        private MapaDados _mapa;
        private Cena _cena;
        private Viagem _viagem;
        private Passeio _passeio;
        private WriteableBitmap _fundo;
        private int _versaoFundo, _lentas;
        private Selo _nosso;
        private DispatcherTimer _tamanhoMudou;

        // Onde está a câmara: a paragem (0 é a região toda), ou -1 antes de o mapa existir; e a quantos metros da linha.
        private int _paragem = -1, _sentidoMapa = 1;
        private bool _aberta = true;
        private Action _aoChegar;

        private bool EmViagem => _viagem != null && _viagem.AVista;

        private static MapaDados LerMapa()
        {
            try
            {
                using (var s = typeof(MainWindow).Assembly.GetManifestResourceStream("mapa.bin")) return s == null ? null : MapaDados.Ler(s);
            }
            catch (Exception e) when (e is InvalidDataException || e is IndexOutOfRangeException) { return null; }
        }

        private void LigarMapa()
        {
            Rolagem.SizeChanged += (s, e) => MapaMudouDeTamanho();
            // Um clique ou a roda do rato na página durante a viagem: chega-se já.
            Rolagem.PreviewMouseDown += (s, e) => { if (EmViagem) { _viagem.Saltar(); e.Handled = true; } };
            Rolagem.PreviewMouseWheel += (s, e) => { if (EmViagem) { _viagem.Saltar(); e.Handled = true; } };
            IsVisibleChanged += (s, e) => { if (!IsVisible) LargarViagem(); };
            StateChanged += (s, e) => { if (WindowState == WindowState.Minimized) LargarViagem(); };
            Closing += (s, e) => { if (!e.Cancel) LargarViagem(); };
        }

        // ---------- O mapa parado ----------

        /// <summary>A zona do conteúdo, em pontos do ecrã dentro da janela.</summary>
        private Int32Rect ZonaDoMapa()
        {
            var fonte = PresentationSource.FromVisual(this);
            if (fonte?.CompositionTarget == null || Rolagem.ActualWidth < 1) return Int32Rect.Empty;
            var m = fonte.CompositionTarget.TransformToDevice;
            var r = Rolagem.TransformToAncestor((Visual)fonte.RootVisual).TransformBounds(new Rect(Rolagem.RenderSize));
            int x = (int)Math.Round(r.X * m.M11), y = (int)Math.Round(r.Y * m.M22);
            return new Int32Rect(x, y, (int)Math.Round(r.Right * m.M11) - x, (int)Math.Round(r.Bottom * m.M22) - y);
        }

        /// <summary>Lê o mapa (já vem a meio desde que o Hub abriu) e mostra-o por trás do Início.</summary>
        private async Task AbrirMapaAsync()
        {
            _mapa = await _mapaALer;
            if (_mapa == null) return;
            _nosso = SeloAutocarro(Color.FromRgb(0x38, 0xBD, 0xF8), Color.FromRgb(0x06, 0x11, 0x1F), 34);
            _cena = new Cena(_mapa, Nomes(), SeloNome("© contribuidores do OpenStreetMap", 11, 0.55));
            _viagem = new Viagem(_cena, _tela, Dispatcher);
            _viagem.Chegou += ChegarViagem;
            _paragem = Math.Max(0, Paginas.Indice(_separador));
            _aberta = MapaAVista;
            AtualizarNaEstrada();
            PintarFundo();
            _ = Task.Run(() => Aquecer(_cena, _mapa));
        }

        /// <summary>
        /// Desenha uma vez, em pequeno, o que a primeira viagem vai desenhar: senão era nela que o .NET compilava tudo e ela saltava.
        /// </summary>
        private static void Aquecer(Cena cena, MapaDados m)
        {
            if (Pc.Fraco) return;
            var tela = new Tela(Cena.Camadas) { Faixas = 1 };
            var ida = new Trajeto(Paginas.Regiao(m, true), Paginas.Paragem(m.Principal, 9, 1, true));
            var r = m.Principal;
            var linha = new Trajeto(Paginas.Paragem(r, 8, 1, true), Paginas.Paragem(r, 1, -1, true), r, r.Paragens[8].Metros, r.Paragens[1].Metros);
            for (int i = 0; i <= 8; i++)
            {
                cena.Desenhar(tela, ida.Em(i / 8.0, out _), 480, 300, new Extras());
                cena.Desenhar(tela, linha.Em(i / 8.0, out _), 480, 300, new Extras());
            }
        }

        /// <summary>A pose da página atual e o que se vê nela.</summary>
        private Pose PoseAtual(Extras extras)
        {
            if (_paragem <= 0)
            {
                PorNaEstrada(extras);
                return Paginas.Regiao(_mapa, _aberta);
            }
            var s = _mapa.Principal.Paragens[_paragem];
            PorNosso(extras, s.Metros);
            return Paginas.Paragem(_mapa.Principal, _paragem, _sentidoMapa, _aberta);
        }

        private void PorNosso(Extras extras, double metros)
        {
            _mapa.Principal.Em(metros, out var x, out var y);
            extras.Autocarros.Add(new AutocarroNoMapa { X = x, Y = y, Selo = _nosso });
        }

        /// <summary>Pinta o mapa parado noutra linha de execução e troca a imagem quando está pronta.</summary>
        private void PintarFundo()
        {
            if (_cena == null || EmViagem) return;
            var zona = ZonaDoMapa();
            if (zona.Width < 50 || zona.Height < 50) return;
            int versao = ++_versaoFundo;
            var extras = new Extras();
            var pose = _daqui = PoseAtual(extras);
            Task.Run(() =>
            {
                int[] pontos;
                lock (_tela)
                {
                    if (versao != _versaoFundo) return;
                    _cena.Desenhar(_tela, pose, zona.Width, zona.Height, extras);
                    pontos = (int[])_tela.Pontos.Clone();
                }
                Dispatcher.BeginInvoke(new Action(() => { if (versao == _versaoFundo) PorFundo(pontos, zona.Width, zona.Height); }));
            });
        }

        private void PorFundo(int[] pontos, int largura, int altura)
        {
            if (pontos == null || pontos.Length != largura * altura) return;
            if (_fundo == null || _fundo.PixelWidth != largura || _fundo.PixelHeight != altura)
            {
                _fundo = new WriteableBitmap(largura, altura, 96, 96, PixelFormats.Bgr32, null);
                var m = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
                MapaFundo.Width = largura / m.M11;
                MapaFundo.Height = altura / m.M22;
                MapaFundo.Source = _fundo;
            }
            _fundo.WritePixels(new Int32Rect(0, 0, largura, altura), pontos, largura * 4, 0);
        }

        /// <summary>Uma barra de aviso que aparece, ou a janela noutro ecrã: o mapa acompanha, depois de o tamanho assentar.</summary>
        private void MapaMudouDeTamanho()
        {
            if (_cena == null) return;
            if (EmViagem) LargarViagem();
            if (_tamanhoMudou == null)
            {
                _tamanhoMudou = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
                _tamanhoMudou.Tick += (s, e) => { _tamanhoMudou.Stop(); PintarFundo(); };
            }
            _tamanhoMudou.Stop();
            _tamanhoMudou.Start();
        }

        // ---------- A viagem ----------

        /// <summary>A página atual deixa o mapa à vista do lado direito (as que precisam da largura toda têm-no escuro por trás).</summary>
        private bool MapaAVista => !_aProcurar && _ficha == null && _separador != "equipa" && _separador != Conta;

        private bool PodeViajar => Anim.Ligadas && !Pc.Fraco && _lentas < 2 && WindowState != WindowState.Minimized && IsVisible;

        /// <summary>
        /// Chamada antes de se construir a página nova: se ela fica noutra paragem, a câmara parte já (a página constrói-se por baixo).
        /// Falso se não há viagem, e então a página entra como sempre.
        /// </summary>
        private bool PartirPara(int sentido, bool animar)
        {
            if (_cena == null) return false;
            int indice = Math.Max(0, Paginas.Indice(_separador));
            bool aberta = MapaAVista, abertaAntes = _aberta;
            if (indice == _paragem)
            {
                _aberta = aberta;
                // A mesma página redesenhada a meio da viagem não a interrompe; outra vista na mesma paragem, sim.
                if (EmViagem && (animar || aberta != abertaAntes)) LargarViagem();
                else if (aberta != abertaAntes) PintarFundo();
                return false;
            }

            var r = _mapa.Principal;
            int de = _paragem;
            _paragem = indice;
            _aberta = aberta;
            if (indice > 0 && de > 0) _sentidoMapa = indice > de ? 1 : -1;
            else if (indice > 0) _sentidoMapa = 1;
            if (!animar || !PodeViajar)
            {
                _metros = indice > 0 ? r.Paragens[indice].Metros : (double?)null;
                LargarViagem();
                PintarFundo();
                return false;
            }

            var ate = PoseAtual(new Extras());
            bool aCaminho = EmViagem;
            Pose daqui;
            if (aCaminho)
            {
                daqui = _viagem.Agora(out var t);
                if (_trajeto.PelaLinha) { _trajeto.Em(t, out var vai); _metros = vai; }
            }
            else daqui = _daqui;
            double metrosAte = indice > 0 ? r.Paragens[indice].Metros : 0;
            _trajeto = indice > 0 && _metros.HasValue ? new Trajeto(daqui, ate, r, _metros.Value, metrosAte) : new Trajeto(daqui, ate);
            _passeio = PasseioDe(_trajeto, indice, metrosAte);
            _daqui = ate;
            _aoChegar = null;
            if (aCaminho) _viagem.Mudar(_passeio);
            else
            {
                var zona = ZonaDoMapa();
                var pai = new WindowInteropHelper(this).Handle;
                // Com um documento aberto, por baixo está o browser, que não se deixa fotografar.
                if (!_viagem.Comecar(pai, zona.X, zona.Y, zona.Width, zona.Height, _passeio, !LeitorAberto)) { PintarFundo(); return false; }
            }
            _aoChegar = () => { if (Vista.Child is FrameworkElement v) EntrarPagina(v, sentido); AndarLinha(true, 300); };
            // O que chegar entretanto (dados da equipa, por exemplo) espera pelo fim da viagem.
            Dispatcher.BeginInvoke(new Action(() => { if (EmViagem) _entradaAte = DateTime.UtcNow.AddMilliseconds(_passeio.Duracao + 500); }), DispatcherPriority.Send);
            return true;
        }

        // A pose em que a câmara está parada, ou para onde vai; e o caminho que está a fazer.
        private Pose _daqui;
        private Trajeto _trajeto;

        /// <summary>Onde vai o nosso autocarro, em metros da linha (null na região, onde não há autocarro nosso).</summary>
        private double? _metros;

        private Passeio PasseioDe(Trajeto trajeto, int indice, double metrosAte)
        {
            bool pelaLinha = trajeto.PelaLinha;
            var parado = indice > 0 ? metrosAte : _metros;
            var naEstrada = new Extras();
            PorNaEstrada(naEstrada);
            bool regiao = !pelaLinha;
            _metros = indice > 0 ? metrosAte : (double?)null;
            return new Passeio
            {
                Duracao = trajeto.Duracao,
                Em = (t, extras) =>
                {
                    var pose = trajeto.Em(t, out var metros);
                    if (regiao) extras.Autocarros.AddRange(naEstrada.Autocarros);
                    // Ao voltar à região, o nosso autocarro só sai de cena no fim.
                    if (pelaLinha) PorNosso(extras, metros);
                    else if (parado.HasValue && (indice > 0 || t < 0.5)) PorNosso(extras, parado.Value);
                    return pose;
                },
            };
        }

        private void ChegarViagem(int[] ultima)
        {
            _lentas = _viagem.Tempos.Count > 10 && _viagem.Tempos.Average() > 36 ? _lentas + 1 : 0;
            MedidasViagem?.Invoke(_viagem);
            var zona = ZonaDoMapa();
            _versaoFundo++;
            PorFundo(ultima, zona.Width, zona.Height);
            var chegar = _aoChegar;
            _aoChegar = null;
            chegar?.Invoke(); // os blocos ficam invisíveis e à espera de entrar
            // Só se tira a janela da viagem depois de o WPF ter desenhado o mesmo por baixo dela.
            int imagens = 0;
            EventHandler porImagem = null;
            porImagem = (s, e) =>
            {
                if (++imagens < 3) return;
                CompositionTarget.Rendering -= porImagem;
                if (chegar != null && _aoChegar != null) return; // já partiu outra vez
                _viagem.Esconder();
            };
            CompositionTarget.Rendering += porImagem;
        }

        /// <summary>Acaba a viagem já, esteja onde estiver, e põe o mapa parado no destino.</summary>
        private void LargarViagem()
        {
            if (!EmViagem) return;
            var chegar = _aoChegar;
            _aoChegar = null;
            _viagem.Esconder();
            PintarFundo();
            if (chegar != null) _entradaAte = DateTime.MinValue;
        }

        /// <summary>Uma tecla durante a viagem chega já ao destino; as setas do menu mudam de destino e não a interrompem.</summary>
        private bool TeclaSaltaViagem(KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { _viagem.Saltar(); e.Handled = true; return true; }
            if (!Separadores.IsKeyboardFocusWithin && (Keyboard.Modifiers & ModifierKeys.Control) == 0) _viagem.Saltar();
            return false;
        }

        /// <summary>Para medir a fluidez (ver MainWindow.MedirAnimacoes.cs).</summary>
        private Action<Viagem> MedidasViagem { get; set; }

        // ---------- Autocarros no Início ----------

        private Horario _horario;
        private List<AutocarroNaEstrada> _naEstrada = new List<AutocarroNaEstrada>();
        private readonly Dictionary<int, Selo> _selosDasLinhas = new Dictionary<int, Selo>();

        private void AtualizarNaEstrada()
        {
            if (_horario == null) _horario = Horario.LerDe(_repo.Root);
            _naEstrada = _horario.NaEstrada(Lisboa.DeUtc(DateTime.UtcNow));
        }

        private void PorNaEstrada(Extras extras)
        {
            foreach (var a in _naEstrada)
            {
                if (!OndeVai(a, out var rota, out var metros)) continue;
                rota.Em(metros, out var x, out var y);
                if (!_selosDasLinhas.TryGetValue(rota.Cor, out var selo))
                    _selosDasLinhas[rota.Cor] = selo = SeloAutocarro(Color.FromRgb((byte)(rota.Cor >> 16), (byte)(rota.Cor >> 8), (byte)rota.Cor), Color.FromRgb(0x06, 0x11, 0x1F), 26);
                extras.Autocarros.Add(new AutocarroNoMapa { X = x, Y = y, Selo = selo });
            }
        }

        /// <summary>A linha e o sítio dela por onde vai um autocarro do horário.</summary>
        private bool OndeVai(AutocarroNaEstrada a, out Rota rota, out double metros)
        {
            metros = 0;
            rota = _mapa.Rotas.FirstOrDefault(r => r.Numero == a.Linha);
            var de = rota?.Paragens.FirstOrDefault(p => p.Nome == a.Ultima);
            var ate = rota?.Paragens.FirstOrDefault(p => p.Nome == a.Proxima);
            if (de == null || ate == null) return false;
            metros = de.Metros + (ate.Metros - de.Metros) * a.Andou;
            return true;
        }

        // ---------- Selos: o que no mapa é letra ou ícone ----------

        private Dictionary<string, Selo> Nomes()
        {
            var d = new Dictionary<string, Selo>();
            foreach (var p in _mapa.Rotas.SelectMany((r, i) => i == 0 ? r.Paragens : new[] { r.Paragens[0], r.Paragens[r.Paragens.Length - 1] }))
                if (!d.ContainsKey(p.Terra)) d[p.Terra] = SeloNome(p.Terra, 13, 0.82);
            return d;
        }

        private Selo SeloNome(string texto, double letra, double fundo)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var t = new FormattedText(texto, System.Globalization.CultureInfo.GetCultureInfo("pt-PT"), FlowDirection.LeftToRight,
                new Typeface((FontFamily)FindResource("Corpo"), FontStyles.Normal, letra > 12 ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), letra, Res("Texto"), dpi.PixelsPerDip);
            double l = Math.Ceiling(t.Width) + 16, a = Math.Ceiling(t.Height) + 6;
            return Desenhar(l, a, dc =>
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(255 * fundo), 0x0B, 0x12, 0x20)), null, new Rect(0, 0, l, a), 6, 6);
                dc.DrawText(t, new Point(8, 3));
            });
        }

        private Selo SeloAutocarro(Color cor, Color traco, double lado)
        {
            var icone = new IconeVetor { Nome = "bus", Tamanho = lado * 0.58, Traco = 2, Foreground = new SolidColorBrush(traco) };
            icone.Measure(new Size(lado, lado));
            icone.Arrange(new Rect(0, 0, lado * 0.58, lado * 0.58));
            return Desenhar(lado + 6, lado + 6, dc =>
            {
                var c = new Point(lado / 2 + 3, lado / 2 + 3);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0x55, 0, 0, 0)), null, new Point(c.X, c.Y + 1.5), lado / 2 + 1.5, lado / 2 + 1.5);
                dc.DrawEllipse(new SolidColorBrush(cor), new Pen(Brushes.White, 2), c, lado / 2 - 1, lado / 2 - 1);
                dc.DrawRectangle(new VisualBrush(icone) { Stretch = Stretch.None }, null, new Rect(c.X - lado * 0.29, c.Y - lado * 0.29, lado * 0.58, lado * 0.58));
            });
        }

        private Selo Desenhar(double largura, double altura, Action<DrawingContext> como)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var v = new DrawingVisual();
            using (var dc = v.RenderOpen()) como(dc);
            int l = (int)Math.Ceiling(largura * dpi.DpiScaleX), a = (int)Math.Ceiling(altura * dpi.DpiScaleY);
            var b = new RenderTargetBitmap(l, a, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            b.Render(v);
            var p = new int[l * a];
            b.CopyPixels(p, l * 4, 0);
            return new Selo(p, l, a);
        }
    }
}

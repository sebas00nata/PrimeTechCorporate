using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// A janela do Hub, sempre em ecrã inteiro. Este ficheiro trata do arranque, da navegação, do leitor,
    /// da cópia local e da instalação; MainWindow.Vistas.cs constrói o que se vê (Início, separadores, fichas…).
    /// </summary>
    public partial class MainWindow : Window
    {
        private RepoInfo _repo;
        private Catalog _catalog;
        private List<GlossaryTerm> _glossario = new List<GlossaryTerm>();
        private Cronograma _cronograma = new Cronograma();
        private StatusInfo _estado = new StatusInfo();
        private ToolState _tools = new ToolState();
        private readonly Settings _settings = Settings.Load(Settings.DefaultPath);
        private readonly DocViewer _viewer;
        private string _docPath;
        private int _abertura; // conta os documentos abertos: só o mais recente mexe no leitor
        private Task<LeituraInicial> _leituraInicial;

        // O que se está a ver
        private string _separador = "inicio";
        private bool _animarNumeros = true;
        private Project _ficha;
        private bool _aProcurar;
        private bool _tracoPendente;
        private double _tracoEm = -1;
        private bool _ecraInteiro;

        /// <param name="leitura">A leitura dos ficheiros que a App já começou.</param>
        internal MainWindow(Task<LeituraInicial> leitura)
        {
            _leituraInicial = leitura;
            InitializeComponent();
            _viewer = new DocViewer(DocHost);
            _viewer.DocumentoMudou += (titulo, path) => { _docPath = path; DocTitulo.Text = titulo; };
            _viewer.ZoomMudou += (z, guardar) =>
            {
                ZoomTexto.Text = Math.Round(z * 100) + "%";
                if (guardar) { _settings.Zoom = z; _settings.Save(Settings.DefaultPath); }
            };

            // A apresentação em ecrã inteiro (tecla F) esconde a barra lateral e a de cima; ao sair, voltam.
            _viewer.EcraInteiroMudou += AplicarEcraInteiro;
            LigarApresentacao();

            ProgramadorBotao.IsChecked = _settings.Programador;
            Loaded += async (s, e) => { MoverTraco(false); await StartAsync(); };
            Separadores.SizeChanged += (s, e) => { if (!_tracoPendente) MoverTraco(false); };
            SizeChanged += (s, e) => AjustarCabecalho();
            // Carregar no separador que já está escolhido também volta à lista dele (sai da ficha ou da procura).
            // Com um documento aberto, carregar no separador dele fecha o documento e volta à lista.
            foreach (var rb in Separadores.Children.OfType<RadioButton>())
                rb.Click += (s, e) => { if (_ficha != null || Procura.Text.Length > 0 || LeitorAberto) IrPara((string)((RadioButton)s).Tag); };
            PreviewKeyDown += Janela_PreviewKeyDown;
            LigarMapa();

            if (Environment.GetEnvironmentVariable("PRIMETECH_HUB_SEGUNDO_PLANO") == "1")
            {
                // Para testes automáticos: abre do tamanho do ecrã mas atrás das outras janelas e sem roubar o foco.
                ShowActivated = false;
                WindowState = WindowState.Normal;
                Left = 0; Top = 0;
                Width = SystemParameters.PrimaryScreenWidth; Height = SystemParameters.PrimaryScreenHeight;
                SourceInitialized += (s, e) => SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle,
                    new IntPtr(1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // HWND_BOTTOM, sem mexer, sem ativar
                LigarMedidor();
                return;
            }
            // Ecrã inteiro sempre: se o Windows tentar pôr a janela "normal", volta a maximizar.
            StateChanged += (s, e) => { if (WindowState == WindowState.Normal) WindowState = WindowState.Maximized; };
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

        // ---------- Arranque ----------

        private async Task StartAsync()
        {
            var leitura = _leituraInicial ?? Task.Run(() => LeituraInicial.Ler(AppDomain.CurrentDomain.BaseDirectory));
            _leituraInicial = null;
            var l = await leitura;
            var dados = l.Dados;
            if (l.Repo != null) _repo = l.Repo;
            else
            {
                // O .exe está sozinho e ainda não há cópia local: cria-a.
                Arranque.Fechar();
                if (!await DownloadAsync()) return;
                _repo = new RepoInfo { Root = LocalCopy.Folder, Mode = HubMode.CopiaLocal };
                dados = await Task.Run(() => DadosHub.Ler(_repo.Root));
            }

            try
            {
                MostrarDados(dados);
                Medidor.Marca("inicio_construido");
                // Primeiro o ecrã, depois o resto: só se continua com o Início já desenhado.
                await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
                Medidor.Marca("inicio_visivel");
            }
            finally
            {
                Arranque.Fechar();
                ComecarEntrada(); // senão a camada do arranque ficava por cima do Hub
            }
            // Só agora, para não atrasar a primeira imagem: abre-se enquanto o «P» se pinta.
            _ = AbrirMapaAsync();

            // A conta (se havia sessão guardada) liga-se em paralelo; até lá o Hub funciona como sem conta.
            _ = RestaurarSessaoAsync();
            if (Environment.GetEnvironmentVariable("PRIMETECH_HUB_SEGUNDO_PLANO") == "1" && Environment.GetEnvironmentVariable("PRIMETECH_HUB_EQUIPA_EXEMPLO") == "1")
                CarregarExemploEquipa();
            await RefreshToolsAsync();
            Medidor.Marca("ferramentas");
            await PrepararLeitorAsync();
        }

        /// <summary>
        /// Prepara o leitor com o Hub já à vista e parado, para o primeiro documento abrir depressa.
        /// Num PC fraco não: são mais 6 processos e uns 110 MB, por isso só quando se abre um documento.
        /// </summary>
        private async Task PrepararLeitorAsync()
        {
            if (Pc.Fraco || !_tools.WebView2) return;
            await Task.Delay(1500);
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            try
            {
                await _viewer.PrepareAsync();
                Medidor.Marca("leitor_pronto");
            }
            catch (Exception) { /* sem WebView2: a barra "Falta instalar" explica, e os documentos abrem fora */ }
        }

        private async Task LoadCatalogAsync() => MostrarDados(await Task.Run(() => DadosHub.Ler(_repo.Root)));

        private void MostrarDados(DadosHub d)
        {
            _catalog = d.Catalogo;
            _glossario = d.Glossario;
            _cronograma = d.Cronograma;
            _estado = d.Estado;
            _videosTodos = d.Videos;
            _viewer.Raiz = _repo.Root;

            AvisoTexto.Text = d.Aviso ?? "";
            AvisoBarra.Visibility = d.Aviso == null ? Visibility.Collapsed : Visibility.Visible;
            UpdateHeader();
            Mostrar();
        }

        private void UpdateHeader()
        {
            if (_repo.Mode == HubMode.Colaborador)
            {
                ModoTexto.Text = "Colaborador · ramo " + (_repo.Branch ?? "?");
                ModoTexto.ToolTip = "Estás no repositório verdadeiro: o que mudares pode ir para o GitHub com um commit.";
            }
            else
            {
                var when = LocalCopy.LastUpdate;
                ModoTexto.Text = "Cópia local" + (when.HasValue ? " · atualizada a " + when.Value.ToString("dd/MM/yyyy HH:mm") : "");
                ModoTexto.ToolTip = "Cópia descarregada do GitHub para este PC. Serve para ver e experimentar; não faz commits.";
            }
            PastaTexto.Text = _repo.Root;

            bool isManagedCopy = string.Equals(NormalizePath(_repo.Root), NormalizePath(LocalCopy.Folder), StringComparison.OrdinalIgnoreCase);
            bool exeInsideCopy = NormalizePath(AppDomain.CurrentDomain.BaseDirectory).StartsWith(NormalizePath(LocalCopy.Folder), StringComparison.OrdinalIgnoreCase);
            bool podeAtualizar = _repo.Mode == HubMode.CopiaLocal && isManagedCopy && !exeInsideCopy;
            AtualizarBotao.Visibility = podeAtualizar ? Visibility.Visible : Visibility.Collapsed;
            // A barra aparece no modo programador e também na cópia local, para a gestão poder atualizar os projetos;
            // a pasta e o "Abrir pasta" são só para o modo programador.
            ProgramadorBarra.Visibility = _settings.Programador || podeAtualizar ? Visibility.Visible : Visibility.Collapsed;
            var soProgramador = _settings.Programador ? Visibility.Visible : Visibility.Collapsed;
            PastaTexto.Visibility = soProgramador;
            PastaBotao.Visibility = soProgramador;
        }

        private static string NormalizePath(string p) => Path.GetFullPath(p).TrimEnd('\\') + "\\";

        // ---------- Navegação ----------

        /// <summary>Mostra a vista certa para o estado atual (procura, ficha ou separador), com uma entrada suave.</summary>
        private void Mostrar(bool animar = true, int sentido = 1)
        {
            if (_catalog == null) return;
            // O que estava a meio (um cartão a crescer, um redesenho à espera) acaba aqui: conta sempre a última vista pedida.
            _acabarVoo?.Invoke();
            Anim.PararRolar(Rolagem);
            _redesenhoPendente?.Stop();
            _redesenhoPendente = null;
            _cartoes.Clear();
            _faixaFicha = null;
            _linha = null;
            _listaEstrada = null;
            _cenaEntra = null;
            AcertarLargura();
            _entradaAte = DateTime.MinValue;
            bool viaja = PartirPara(sentido, animar && !EntradaPorCima);
            _animarNumeros = animar; // ao redesenhar (por exemplo, quando a equipa acaba de ler) os números não voltam a contar
            FrameworkElement vista;
            if (_aProcurar) vista = VistaProcura(Procura.Text);
            else if (_ficha != null) vista = VistaFicha(_ficha);
            else if (_separador == "inicio") vista = VistaInicio();
            else if (_separador == "glossario") vista = VistaGlossario();
            else if (_separador == PaginaVideos) vista = VistaVideos();
            else if (_separador == "equipa") vista = VistaEquipa();
            else if (_separador == Conta) vista = VistaConta();
            else vista = VistaGrupo(_separador);

            Vista.Child = vista;
            Migalhas.Text = OndeEstou();
            Rolagem.ScrollToTop();
            if (EntradaPorCima) return; // no arranque, a vista entra quando o «P» acabar (ver MainWindow.Entrada.cs)
            if (viaja) return; // os blocos entram quando a câmara chegar (ver MainWindow.Mapa.cs)
            if (animar) EntrarPagina(vista, sentido);
            AcordarPagina(animar, 300);
        }

        private void Separador_Checked(object sender, RoutedEventArgs e)
        {
            if (!(sender is RadioButton rb) || !IsLoaded) return;
            if (LeitorAberto) CloseDoc(); // a barra lateral está sempre à vista: mudar de funcionalidade fecha o documento
            int sentido = Navegacao.Sentido(Separadores.Children.OfType<RadioButton>().Select(r => (string)r.Tag).ToList(), _separador, (string)rb.Tag);
            _separador = (string)rb.Tag;
            _ficha = null;
            MarcarConta();
            if (_aProcurar || Procura.Text.Length > 0) { _aProcurar = false; Procura.Text = ""; }
            // O separador escolhido fica a negrito e muda de largura: o traço só desliza depois de as medidas
            // novas estarem feitas (senão o SizeChanged cortava a animação e o traço saltava).
            _tracoPendente = true;
            Dispatcher.BeginInvoke(new Action(() => { _tracoPendente = false; MoverTraco(true); }),
                System.Windows.Threading.DispatcherPriority.Loaded);
            Mostrar(sentido: sentido);
            // A Equipa lê-se sempre que se abre (mostra logo o que já havia e atualiza a seguir).
            if (_separador == "equipa" && _conta == EstadoConta.ComConta) _ = LerEquipaAsync();
        }

        private void IrPara(string separador)
        {
            var rb = Separadores.Children.OfType<RadioButton>().FirstOrDefault(r => (string)r.Tag == separador);
            if (rb == null) return;
            if (LeitorAberto) CloseDoc();
            if (rb.IsChecked == true) { _ficha = null; _aProcurar = false; Procura.Text = ""; Mostrar(); }
            else rb.IsChecked = true;
        }

        /// <summary>O autocarro e o fundo do menu deslizam para o item escolhido.</summary>
        private void MoverTraco(bool animar)
        {
            var rb = Separadores.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true);
            FundoEscolhido.Visibility = Autocarro.Visibility = rb == null ? Visibility.Collapsed : Visibility.Visible; // na página da conta não há nenhum escolhido
            if (rb == null || rb.ActualHeight <= 0 || !rb.IsVisible) return;
            double topo = rb.TransformToAncestor(Separadores).Transform(new Point(0, 0)).Y;
            if (!animar && topo == _tracoEm) return; // já lá está, ou vai a caminho: não corta a animação
            _tracoEm = topo;
            if (animar)
            {
                Anim.Para(FundoY, TranslateTransform.YProperty, topo, 260);
                // O autocarro do menu chega ao mesmo tempo que a câmara.
                Anim.Para(AutocarroY, TranslateTransform.YProperty, topo, EmViagem ? (int)_passeio.Duracao : 320);
            }
            else
            {
                FundoY.BeginAnimation(TranslateTransform.YProperty, null);
                FundoY.Y = topo;
                AutocarroY.BeginAnimation(TranslateTransform.YProperty, null);
                AutocarroY.Y = topo;
            }
        }

        /// <summary>O texto da barra de cima: onde se está (por exemplo, "Sites  ›  Site da empresa").</summary>
        private string OndeEstou()
        {
            if (_aProcurar) return "Procura";
            var nome = NomeSeparador(_separador);
            return _ficha != null ? nome + "  ›  " + _ficha.Nome : nome;
        }

        private string NomeSeparador(string tag)
        {
            if (tag == Conta) return "A minha conta";
            var rb = Separadores.Children.OfType<RadioButton>().FirstOrDefault(r => (string)r.Tag == tag);
            return rb != null ? System.Windows.Automation.AutomationProperties.GetName(rb) : tag;
        }

        private void Marca_Click(object sender, RoutedEventArgs e) => IrPara("inicio");

        // ---------- Procura ----------

        private void Procura_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_catalog == null) return;
            bool antes = _aProcurar;
            _aProcurar = Procura.Text.Trim().Length > 0;
            if (_aProcurar && LeitorAberto) CloseDoc(); // procurar com um documento aberto mostra os resultados
            if (_aProcurar || antes)
            {
                if (_aProcurar) _ficha = null;
                // Só anima ao entrar ou sair da procura; enquanto se escreve, os resultados trocam logo.
                Mostrar(animar: _aProcurar != antes);
            }
        }

        private void Procura_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && Procura.Text.Length > 0) { Procura.Text = ""; e.Handled = true; }
        }

        private void Janela_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (EntradaPorCima) { SaltarEntrada(); e.Handled = true; return; }
            if (VideoAberto) { _leitorVideo.Tecla(e); return; }
            if (EmViagem && TeclaSaltaViagem(e)) return;
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            if (_painelAberto)
            {
                if (e.Key == Key.Escape) { if (!_aGuardar) FecharPainel(); e.Handled = true; }
                return;
            }
            if (Visualizador.Visibility == Visibility.Visible)
            {
                // Em ecrã inteiro, o Esc só sai do ecrã inteiro (como num browser); depois fecha o documento.
                // Na apresentação, com um documento aberto por cima do slide, fecha primeiro esse documento.
                if (e.Key == Key.Escape && VoltarAoSlide()) e.Handled = true;
                else if (e.Key == Key.Escape && _ecraInteiro) { _viewer.SairEcraInteiro(); AplicarEcraInteiro(false); e.Handled = true; }
                else if (e.Key == Key.Escape) { CloseDoc(); e.Handled = true; }
                else if (ctrl && (e.Key == Key.OemPlus || e.Key == Key.Add)) { MudarZoom(+0.1); e.Handled = true; }
                else if (ctrl && (e.Key == Key.OemMinus || e.Key == Key.Subtract)) { MudarZoom(-0.1); e.Handled = true; }
                else if (ctrl && e.Key == Key.P) { Imprimir_Click(this, null); e.Handled = true; }
                else if (ctrl && e.Key == Key.F && !_ecraInteiro) { Procura.Focus(); Procura.SelectAll(); e.Handled = true; }
                return;
            }
            if (ctrl && e.Key == Key.F) { Procura.Focus(); Procura.SelectAll(); e.Handled = true; }
            // Esc: primeiro limpa a procura (esteja onde estiver o foco), depois fecha a ficha.
            else if (e.Key == Key.Escape && Procura.Text.Length > 0) { Procura.Text = ""; e.Handled = true; }
            else if (e.Key == Key.Escape && _ficha != null) { FecharFicha(); e.Handled = true; }
            else if (e.Key == Key.Escape && _seguido != null && _separador == "inicio") { Seguir(null); e.Handled = true; }
        }

        // ---------- Modo programador ----------

        private void Programador_Changed(object sender, RoutedEventArgs e)
        {
            _settings.Programador = ProgramadorBotao.IsChecked == true;
            _settings.Save(Settings.DefaultPath);
            if (_repo == null) return;
            UpdateHeader();
            UpdateFalta();
            Mostrar(animar: false);
            // O Visual Studio só se procura quando é preciso: na primeira vez que se liga o modo programador.
            if (_settings.Programador && !_vsProcurado) _ = RefreshToolsAsync();
        }

        // ---------- Botões dos projetos ----------

        private async Task RunAsync(Project p, ProjectAction a)
        {
            try
            {
                if (a.Kind == ActionKind.Viewer) { await OpenDocAsync(p.Nome, a.Alvo); return; }
                Launcher.Run(a, _tools);
            }
            catch (InvalidOperationException ex)
            {
                Mensagem(ex.Message, TipoNota.Aviso);
            }
            catch (Win32Exception ex)
            {
                Mensagem("Não foi possível abrir \"" + p.Nome + "\":\n" + ex.Message +
                         (a.Kind == ActionKind.Shell ? "\n\nTalvez falte o programa para este tipo de ficheiro (por exemplo, o draw.io)." : ""),
                         TipoNota.Aviso);
            }
        }

        // ---------- Leitor ----------

        private async Task OpenDocAsync(string titulo, string path)
        {
            _docPath = path;
            DocTitulo.Text = Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase) ? DocViewer.Titulo(path) : titulo;
            Visualizador.Visibility = Visibility.Visible;
            DarLugarAsNotas(); // uma nota que já cá estava ficava tapada pelo documento
            Migalhas.Visibility = Visibility.Collapsed;
            LeitorEsquerda.Visibility = LeitorFerramentas.Visibility = Visibility.Visible;
            Anim.Entrar(LeitorEsquerda, 0, -6, 200);
            Anim.Entrar(LeitorFerramentas, 0, -6, 200);
            Medidor.Marca("documento_pedido");
            int vez = ++_abertura;
            _ = AvisarSeDemorarAsync(vez);
            try
            {
                await _viewer.ShowAsync(path, _settings.Zoom, esconder: true);
                if (vez != _abertura) return; // fechou-se entretanto
                AcabarEspera();
                Medidor.Marca("documento_visivel");
                ZoomTexto.Text = Math.Round(_viewer.Zoom * 100) + "%";
            }
            catch (Exception ex)
            {
                if (vez != _abertura) return;
                CloseDoc();
                Mensagem("Não foi possível mostrar o documento dentro do Hub" +
                         (_tools.WebView2 ? "" : " (falta o WebView2)") + ". Vai abrir fora.\n\n" + ex.Message, TipoNota.Aviso);
                OpenOutside(path);
            }
        }

        /// <summary>Se o documento demorar, diz que está a abrir (nos rápidos não chega a aparecer nada).</summary>
        private async Task AvisarSeDemorarAsync(int vez)
        {
            _aAbrir = true;
            DocEspera.Visibility = Visibility.Collapsed;
            await Task.Delay(250);
            if (_aAbrir && vez == _abertura) DocEspera.Visibility = Visibility.Visible;
        }

        private void AcabarEspera()
        {
            _aAbrir = false;
            DocEspera.Visibility = Visibility.Collapsed;
        }

        private bool _aAbrir;

        private void CloseDoc()
        {
            _abertura++;
            AcabarEspera();
            _viewer.Clear();
            _documentoNoSlide = false;
            AplicarEcraInteiro(false);
            Visualizador.Visibility = Visibility.Collapsed;
            LeitorEsquerda.Visibility = LeitorFerramentas.Visibility = Visibility.Collapsed;
            Migalhas.Visibility = Visibility.Visible;
            Focus();
        }

        private void Voltar_Click(object sender, RoutedEventArgs e) => CloseDoc();

        private bool LeitorAberto => Visualizador.Visibility == Visibility.Visible;

        /// <summary>Ecrã inteiro da apresentação: só o documento, sem a barra lateral nem a de cima.</summary>
        private void AplicarEcraInteiro(bool cheio)
        {
            _ecraInteiro = cheio;
            var v = cheio ? Visibility.Collapsed : Visibility.Visible;
            Lateral.Visibility = v;
            BarraTopo.Visibility = v;
            AjustarCabecalho();
        }

        private void Fora_Click(object sender, RoutedEventArgs e)
        {
            if (_docPath != null) OpenOutside(_docPath);
        }

        private void MudarZoom(double delta)
        {
            var z = Math.Max(Settings.ZoomMin, Math.Min(Settings.ZoomMax, Math.Round(_viewer.Zoom + delta, 2)));
            _viewer.SetZoom(z);
        }

        private void ZoomMenos_Click(object sender, RoutedEventArgs e) => MudarZoom(-0.1);
        private void ZoomMais_Click(object sender, RoutedEventArgs e) => MudarZoom(+0.1);

        private async void Imprimir_Click(object sender, RoutedEventArgs e)
        {
            try { await _viewer.PrintAsync(); }
            catch (Exception ex) { Mensagem("Não foi possível imprimir: " + ex.Message, TipoNota.Aviso); }
        }

        private void OpenOutside(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Win32Exception ex) { Mensagem(ex.Message, TipoNota.Aviso); }
        }

        // ---------- Janela ----------

        private void Minimizar_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Fechar_Click(object sender, RoutedEventArgs e) => Close();

        // ---------- Cópia local ----------

        private async Task<bool> DownloadAsync()
        {
            AcabarEntrada();
            var def = Catalog.LoadDefault();
            Rolagem.Visibility = Visibility.Collapsed;
            Estado.Visibility = Visibility.Visible;
            TentarBotao.Visibility = Visibility.Collapsed;
            EstadoTitulo.Text = "A preparar os projetos";
            EstadoTexto.Text = "A descarregar os projetos do GitHub…";
            AtualizarBotao.IsEnabled = false;
            try
            {
                await LocalCopy.DownloadAsync(_catalog?.Repositorio ?? def.Repositorio, _catalog?.Ramo ?? def.Ramo,
                    new Progress<string>(t => EstadoTexto.Text = t));
                Estado.Visibility = Visibility.Collapsed;
                Rolagem.Visibility = Visibility.Visible;
                return true;
            }
            catch (Exception ex)
            {
                var motivo = ex is CopyInUseException
                    ? ex.Message
                    : "Confirme a ligação à internet e tente outra vez.\n(" + ex.GetBaseException().Message + ")";

                if (_repo != null && LocalCopy.Exists)
                {
                    // Era uma atualização: a cópia antiga continua lá, por isso volta-se à lista.
                    Estado.Visibility = Visibility.Collapsed;
                    Rolagem.Visibility = Visibility.Visible;
                    Mensagem("Não foi possível atualizar a cópia. " + motivo, TipoNota.Aviso);
                    return false;
                }

                EstadoTitulo.Text = "Não foi possível preparar os projetos";
                EstadoTexto.Text = motivo;
                TentarBotao.Visibility = Visibility.Visible;
                return false;
            }
            finally
            {
                AtualizarBotao.IsEnabled = true;
            }
        }

        private async void Tentar_Click(object sender, RoutedEventArgs e)
        {
            if (_repo == null) { await StartAsync(); return; }
            if (await DownloadAsync()) await LoadCatalogAsync();
        }

        private async void Atualizar_Click(object sender, RoutedEventArgs e)
        {
            if (!await Perguntar("Atualizar a cópia?",
                "Vai descarregar outra vez os projetos do GitHub (ramo " + _catalog.Ramo + ").\n\n" +
                "O que mudou na cópia local deste PC perde-se. Fecha primeiro o VS Code se tiver lá algum projeto aberto.", "Atualizar")) return;
            if (await DownloadAsync()) await LoadCatalogAsync();
        }

        private void PastaRepo_Click(object sender, RoutedEventArgs e)
        {
            if (_repo != null) Launcher.Run(new ProjectAction("Pasta", ActionKind.Folder, _repo.Root, false), _tools);
        }

        // ---------- Preparar o PC ----------

        private bool _vsProcurado;

        private async Task RefreshToolsAsync()
        {
            bool tinhaVs = TemVs, comVs;
            do
            {
                comVs = _settings.Programador;
                _tools = await Task.Run(() => Tools.Detect(comVs));
            } while (_settings.Programador && !comVs); // ligou-se o modo programador a meio
            _vsProcurado = comVs;
            UpdateFalta();
            // Do que se procura, só o Visual Studio muda os botões dos cartões, e só no modo programador.
            if (_catalog != null && _settings.Programador && TemVs != tinhaVs) RedesenharComCalma();
        }

        private List<Missing> Falta() => Setup.Check(_tools, _repo?.Mode ?? HubMode.CopiaLocal, _settings.Programador);

        private void UpdateFalta()
        {
            // A barra muda o tamanho da página e cortava a abertura a meio: espera por ela.
            _faltaPorMostrar = EntradaPorCima;
            if (_faltaPorMostrar) return;
            var falta = Falta();
            if (falta.Count == 0)
            {
                FaltaBarra.Visibility = Visibility.Collapsed;
                return;
            }
            FaltaTexto.Text = "Falta instalar: " + string.Join(", ", falta.Select(m => m.Nome)) + "." +
                              (falta.Contains(Setup.WebView2Item) ? " Sem ele, os documentos abrem fora do Hub." : "") +
                              (falta.Contains(Setup.VsCodeItem) ? " Sem o VS Code, o código não abre." : "");
            InstalarBotao.Content = _tools.Winget ? "Instalar agora" : "Abrir páginas de download";
            FaltaBarra.Visibility = Visibility.Visible;
        }

        private async void Verificar_Click(object sender, RoutedEventArgs e) => await RefreshToolsAsync();

        private async void Instalar_Click(object sender, RoutedEventArgs e)
        {
            var falta = Falta();
            if (falta.Count == 0) return;

            if (!_tools.Winget)
            {
                foreach (var m in falta) OpenOutside(m.Pagina);
                return;
            }

            if (!await Perguntar("Instalar o que falta?",
                "Vai instalar: " + string.Join(", ", falta.Select(m => m.Nome)) + ".\n\n" +
                "Abre-se uma janela preta com a instalação (pode pedir autorização do Windows). Quando acabar, o Hub verifica outra vez.", "Instalar")) return;

            var script = Path.Combine(Path.GetTempPath(), "primetech-hub-instalar.cmd");
            File.WriteAllText(script, Setup.BuildScript(falta, _tools.VsCode), new UTF8Encoding(false));

            InstalarBotao.IsEnabled = false;
            FaltaTexto.Text = "A instalar… (veja a janela da instalação)";
            try
            {
                using (var p = Process.Start(new ProcessStartInfo("cmd.exe", "/c \"\"" + script + "\"\"") { UseShellExecute = true }))
                    await Task.Run(() => p.WaitForExit());
            }
            catch (Win32Exception ex)
            {
                Mensagem(ex.Message, TipoNota.Aviso);
            }
            finally
            {
                InstalarBotao.IsEnabled = true;
            }
            await RefreshToolsAsync();
        }
    }
}

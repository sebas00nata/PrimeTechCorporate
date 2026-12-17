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
using System.Windows.Input;
using System.Windows.Media;
using PrimeTechHub.Core;

namespace PrimeTechHub
{
    public partial class MainWindow : Window
    {
        private static readonly string[] GroupOrder = { "Sites", "App", "Base de dados", "Apresentação e guiões", "Documentação" };

        private RepoInfo _repo;
        private Catalog _catalog;
        private ToolState _tools = new ToolState();
        private DocViewer _viewer;
        private string _docPath;

        public MainWindow()
        {
            InitializeComponent();
            _viewer = new DocViewer(DocHost);
            Loaded += async (s, e) => await StartAsync();
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape && Visualizador.Visibility == Visibility.Visible) { CloseDoc(); e.Handled = true; }
            };
        }

        // ---------- Arranque ----------

        private async Task StartAsync()
        {
            _repo = RepoLocator.Find(AppDomain.CurrentDomain.BaseDirectory);
            if (_repo == null)
            {
                // O .exe está sozinho: usa (ou cria) a cópia local.
                if (!LocalCopy.Exists && !await DownloadAsync()) return;
                _repo = new RepoInfo { Root = LocalCopy.Folder, Mode = HubMode.CopiaLocal };
            }

            LoadCatalog();
            await RefreshToolsAsync();
        }

        private void LoadCatalog()
        {
            _catalog = Catalog.LoadFrom(_repo.Root, out var aviso);
            AvisoTexto.Text = aviso ?? "";
            AvisoBarra.Visibility = aviso == null ? Visibility.Collapsed : Visibility.Visible;
            UpdateHeader();
            BuildCards();
        }

        private void UpdateHeader()
        {
            if (_repo.Mode == HubMode.Colaborador)
            {
                ModoTexto.Text = "Colaborador · ramo " + (_repo.Branch ?? "?");
                ModoPill.ToolTip = "Estás no repositório verdadeiro: o que mudares pode ir para o GitHub com um commit.";
            }
            else
            {
                var when = LocalCopy.LastUpdate;
                ModoTexto.Text = "Cópia local" + (when.HasValue ? " · atualizada a " + when.Value.ToString("dd/MM/yyyy HH:mm") : "");
                ModoPill.ToolTip = "Cópia descarregada do GitHub para este PC. Serve para ver e experimentar; não faz commits.";
            }
            PastaTexto.Text = _repo.Root;

            bool isManagedCopy = string.Equals(Normalize(_repo.Root), Normalize(LocalCopy.Folder), StringComparison.OrdinalIgnoreCase);
            bool exeInsideCopy = Normalize(AppDomain.CurrentDomain.BaseDirectory).StartsWith(Normalize(LocalCopy.Folder), StringComparison.OrdinalIgnoreCase);
            AtualizarBotao.Visibility = _repo.Mode == HubMode.CopiaLocal && isManagedCopy && !exeInsideCopy ? Visibility.Visible : Visibility.Collapsed;
        }

        private static string Normalize(string p) => Path.GetFullPath(p).TrimEnd('\\') + "\\";

        // ---------- Cartões ----------

        private void BuildCards()
        {
            Grupos.Children.Clear();
            bool temVs = _tools.VisualStudio != null;

            var grupos = _catalog.Projetos
                .GroupBy(p => p.Grupo)
                .OrderBy(g => { var i = Array.IndexOf(GroupOrder, g.Key); return i < 0 ? int.MaxValue : i; })
                .ThenBy(g => g.Key);

            foreach (var g in grupos)
            {
                Grupos.Children.Add(new TextBlock
                {
                    Text = g.Key.ToUpperInvariant(),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)FindResource("TextoSuave"),
                    Margin = new Thickness(0, Grupos.Children.Count == 0 ? 0 : 14, 0, 10),
                });
                var wrap = new WrapPanel();
                foreach (var p in g) wrap.Children.Add(BuildCard(p, temVs));
                Grupos.Children.Add(wrap);
            }
        }

        private UIElement BuildCard(Project p, bool temVs)
        {
            bool exists = ProjectActions.Exists(p, _repo.Root);
            var card = new Border
            {
                Background = (Brush)FindResource("Cartao"),
                BorderBrush = (Brush)FindResource("Linha"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 16, 18, 10),
                Width = 330,
                Margin = new Thickness(0, 0, 14, 14),
            };
            card.MouseEnter += (s, e) => card.BorderBrush = (Brush)FindResource("Destaque");
            card.MouseLeave += (s, e) => card.BorderBrush = (Brush)FindResource("Linha");

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = ProjectActions.TipoLabel(p.Tipo),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("Destaque"),
            });
            sp.Children.Add(new TextBlock
            {
                Text = p.Nome,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 4, 0, 4),
                TextTrimming = TextTrimming.CharacterEllipsis,
            });
            sp.Children.Add(new TextBlock
            {
                Text = p.Descricao ?? "",
                FontSize = 13,
                Foreground = (Brush)FindResource("TextoSuave"),
                TextWrapping = TextWrapping.Wrap,
                MinHeight = 36,
                Margin = new Thickness(0, 0, 0, 12),
            });
            if (!exists)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = "Não encontrado nesta cópia: " + p.Caminho,
                    FontSize = 12,
                    Foreground = (Brush)FindResource("Aviso"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, -4, 0, 10),
                });
            }

            var buttons = new WrapPanel();
            foreach (var a in ProjectActions.For(p, _repo.Root, temVs))
            {
                var b = new Button
                {
                    Content = a.Rotulo,
                    Style = (Style)FindResource(a.Principal ? "BotaoPrincipal" : "BotaoSecundario"),
                    IsEnabled = exists || a.Kind == ActionKind.Browser,
                    ToolTip = TooltipFor(a),
                };
                AutomationName(b, a.Rotulo + " · " + p.Nome);
                var action = a;
                b.Click += async (s, e) => await RunAsync(p, action);
                buttons.Children.Add(b);
            }
            sp.Children.Add(buttons);
            card.Child = sp;
            return card;
        }

        private static void AutomationName(DependencyObject o, string name) =>
            System.Windows.Automation.AutomationProperties.SetName(o, name);

        private static string TooltipFor(ProjectAction a)
        {
            switch (a.Kind)
            {
                case ActionKind.VsCode: return "Abre no VS Code";
                case ActionKind.VisualStudio: return "Abre no Visual Studio";
                case ActionKind.Browser: return a.Alvo;
                case ActionKind.Viewer: return "Abre aqui, dentro do Hub";
                case ActionKind.Shell: return "Abre no programa do Windows para este ficheiro";
                default: return "Abre a pasta no Explorador";
            }
        }

        private async Task RunAsync(Project p, ProjectAction a)
        {
            try
            {
                if (a.Kind == ActionKind.Viewer) { await OpenDocAsync(p.Nome, a.Alvo); return; }
                Launcher.Run(a, _tools);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, "PrimeTech Hub", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Win32Exception ex)
            {
                MessageBox.Show(this, "Não foi possível abrir \"" + p.Nome + "\":\n" + ex.Message +
                                      (a.Kind == ActionKind.Shell ? "\n\nTalvez falte o programa para este tipo de ficheiro (por exemplo, o draw.io)." : ""),
                    "PrimeTech Hub", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ---------- Visualizador ----------

        private async Task OpenDocAsync(string titulo, string path)
        {
            _docPath = path;
            DocTitulo.Text = titulo;
            Visualizador.Visibility = Visibility.Visible;
            try
            {
                await _viewer.ShowAsync(path);
            }
            catch (Exception ex)
            {
                CloseDoc();
                MessageBox.Show(this, "Não foi possível mostrar o documento dentro do Hub" +
                                      (_tools.WebView2 ? "" : " (falta o WebView2)") + ". Vai abrir fora.\n\n" + ex.Message,
                    "PrimeTech Hub", MessageBoxButton.OK, MessageBoxImage.Information);
                OpenOutside(path);
            }
        }

        private void CloseDoc()
        {
            _viewer.Clear();
            Visualizador.Visibility = Visibility.Collapsed;
        }

        private void Voltar_Click(object sender, RoutedEventArgs e) => CloseDoc();

        private void Fora_Click(object sender, RoutedEventArgs e)
        {
            if (_docPath != null) OpenOutside(_docPath);
        }

        private void OpenOutside(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Win32Exception ex) { MessageBox.Show(this, ex.Message, "PrimeTech Hub", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        // ---------- Cópia local ----------

        private async Task<bool> DownloadAsync()
        {
            var def = Catalog.LoadDefault();
            Lista.Visibility = Visibility.Collapsed;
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
                Lista.Visibility = Visibility.Visible;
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
                    Lista.Visibility = Visibility.Visible;
                    MessageBox.Show(this, "Não foi possível atualizar a cópia. " + motivo, "PrimeTech Hub",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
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
            if (await DownloadAsync()) LoadCatalog();
        }

        private async void Atualizar_Click(object sender, RoutedEventArgs e)
        {
            var r = MessageBox.Show(this,
                "Vai descarregar outra vez os projetos do GitHub (ramo " + _catalog.Ramo + ").\n\n" +
                "O que mudou na cópia local deste PC perde-se. Feche primeiro o VS Code se tiver lá algum projeto aberto.\n\nContinuar?",
                "Atualizar cópia", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;
            if (await DownloadAsync()) LoadCatalog();
        }

        private void PastaRepo_Click(object sender, RoutedEventArgs e)
        {
            if (_repo != null) Launcher.Run(new ProjectAction("Pasta", ActionKind.Folder, _repo.Root, false), _tools);
        }

        // ---------- Preparar o PC ----------

        private async Task RefreshToolsAsync()
        {
            _tools = await Task.Run(() => Tools.Detect());
            var falta = Setup.Check(_tools, _repo?.Mode ?? HubMode.CopiaLocal);
            if (falta.Count == 0)
            {
                FaltaBarra.Visibility = Visibility.Collapsed;
            }
            else
            {
                FaltaTexto.Text = "Falta instalar: " + string.Join(", ", falta.Select(m => m.Nome)) + "." +
                                  (falta.Contains(Setup.VsCodeItem) ? " Sem o VS Code, os projetos não abrem." : "");
                InstalarBotao.Content = _tools.Winget ? "Instalar agora" : "Abrir páginas de download";
                FaltaBarra.Visibility = Visibility.Visible;
            }
            if (_catalog != null) BuildCards();
        }

        private async void Verificar_Click(object sender, RoutedEventArgs e) => await RefreshToolsAsync();

        private async void Instalar_Click(object sender, RoutedEventArgs e)
        {
            var falta = Setup.Check(_tools, _repo?.Mode ?? HubMode.CopiaLocal);
            if (falta.Count == 0) return;

            if (!_tools.Winget)
            {
                foreach (var m in falta) OpenOutside(m.Pagina);
                return;
            }

            var r = MessageBox.Show(this,
                "Vai instalar: " + string.Join(", ", falta.Select(m => m.Nome)) + ".\n\n" +
                "Abre-se uma janela preta com a instalação (pode pedir autorização do Windows). Quando acabar, o Hub verifica outra vez.\n\nContinuar?",
                "Instalar o que falta", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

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
                MessageBox.Show(this, ex.Message, "PrimeTech Hub", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                InstalarBotao.IsEnabled = true;
            }
            await RefreshToolsAsync();
        }
    }
}

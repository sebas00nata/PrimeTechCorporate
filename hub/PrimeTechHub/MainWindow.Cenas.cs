using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// O que há em cada paragem além dos cartões: o telemóvel com a app, os sites em janelas, a base de dados desenhada e o palco da apresentação.
    /// Se faltar alguma coisa nesta cópia do projeto (uma imagem, o diagrama), a página fica só com os cartões.
    /// </summary>
    public partial class MainWindow
    {
        // O que a cena faz quando a página aparece (abrir a cortina, acender as ligações). Falso: já feito, sem movimento.
        private Action<bool> _cenaEntra;

        private double PontosPorUnidade => VisualTreeHelper.GetDpi(this).DpiScaleX;

        /// <summary>A cena de uma página, ou null se não a tem.</summary>
        private FrameworkElement CenaDe(string grupo, List<Project> projetos)
        {
            switch (grupo)
            {
                case "App": return CenaApp(projetos);
                case "Base de dados": return CenaBaseDeDados();
                case "Apresentação e guiões": return CenaPalco();
                default: return null;
            }
        }

        /// <summary>Um botão de uma lista em que um está escolhido.</summary>
        private Button Escolha(UIElement conteudo, string nome, Action aoEscolher)
        {
            var b = new Button
            {
                Style = (Style)FindResource("BotaoTexto"), Content = conteudo, Padding = new Thickness(16, 12, 16, 13), Margin = new Thickness(0, 0, 0, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            };
            AutomationProperties.SetName(b, nome);
            b.Click += (s, e) => aoEscolher();
            return b;
        }

        private void MarcarEscolha(Button b, bool sim)
        {
            b.Background = sim ? Res("DestaqueFundo") : Brushes.Transparent;
            AutomationProperties.SetItemStatus(b, sim ? "Escolhido" : "");
        }

        // ---------- App ----------

        private static readonly (string Imagem, string Nome, string Frase)[] EcrasDaApp =
        {
            ("app/inicio.png", "Início", "Os próximos autocarros da tua paragem e quanto falta para cada um."),
            ("app/autocarros.png", "Autocarros", "As cinco linhas, com as paragens e as viagens de hoje."),
            ("app/mapa.png", "Mapa", "O percurso de cada linha e as paragens no mapa."),
        };

        private FrameworkElement CenaApp(List<Project> projetos)
        {
            var caminhos = EcrasDaApp.Select(e => Imagens.Caminho(_repo.Root, e.Imagem)).ToList();
            if (caminhos.Contains(null)) return null;

            double altura = Math.Max(420, Math.Min(600, Rolagem.ActualHeight - 190));
            var telemovel = new Telemovel(caminhos, altura, PontosPorUnidade) { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(36, 0, 0, 0) };

            var lista = new StackPanel { Margin = new Thickness(-16, 0, 0, 20) };
            var botoes = new List<Button>();
            void Escolher(int qual)
            {
                telemovel.Mostrar(qual);
                for (int i = 0; i < botoes.Count; i++) MarcarEscolha(botoes[i], i == qual);
            }
            for (int i = 0; i < EcrasDaApp.Length; i++)
            {
                int qual = i;
                var sp = new StackPanel();
                sp.Children.Add(Texto(EcrasDaApp[i].Nome, 18, "Texto", FontWeights.SemiBold, true));
                var frase = Texto(EcrasDaApp[i].Frase, 14, "TextoSuave");
                frase.Margin = new Thickness(0, 4, 0, 0);
                sp.Children.Add(frase);
                var b = Escolha(sp, "Ver o ecrã " + EcrasDaApp[i].Nome + ". " + EcrasDaApp[i].Frase, () => Escolher(qual));
                botoes.Add(b);
                lista.Children.Add(b);
            }
            Escolher(0);
            telemovel.Escolhido += Escolher;

            var esquerda = new StackPanel();
            esquerda.Children.Add(lista);
            var cartoes = Grelha(1);
            foreach (var p in projetos) cartoes.Children.Add(CartaoProjeto(p));
            esquerda.Children.Add(cartoes);

            var g = new Grid { Tag = "blocos" };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(esquerda);
            Grid.SetColumn(telemovel, 1);
            g.Children.Add(telemovel);
            return g;
        }

        // ---------- Sites ----------

        /// <summary>A página de um site, numa janela, para pôr no cimo do cartão dele. Null se não houver imagem.</summary>
        private FrameworkElement JanelaDoSite(Project p)
        {
            if (p.Grupo != "Sites") return null;
            var caminho = Imagens.Caminho(_repo.Root, "sites/" + (p.Caminho == "busstrack" ? "busstrack.png" : p.Caminho == "site-empresa" ? "empresa.png" : "-"));
            if (caminho == null) return null;
            double largura = LarguraConteudo / Colunas(300) - 16 - 44;
            var pagina = new Image { Stretch = Stretch.UniformToFill };
            Imagens.Por(pagina, caminho, (int)Math.Round(largura * PontosPorUnidade * 1.05));
            var barra = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < 3; i++) barra.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = Res("Contorno"), Margin = new Thickness(0, 0, 6, 0) });
            var janela = new Grid { Height = 28 + largura * 900 / 1440 };
            janela.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
            janela.RowDefinitions.Add(new RowDefinition());
            janela.Children.Add(barra);
            Grid.SetRow(pagina, 1);
            janela.Children.Add(pagina);
            janela.SizeChanged += (s, e) => janela.Clip = new RectangleGeometry(new Rect(e.NewSize), 9, 9);
            return new Border
            {
                Background = Res("CaixaFundo"), BorderBrush = Res("LinhaForte"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 0, 20), Child = janela,
            };
        }

        // ---------- Base de dados ----------

        private FrameworkElement CenaBaseDeDados()
        {
            var bd = DiagramaBd.LerDe(_repo.Root);
            if (bd == null) return null;
            const double AlturaCaixa = 46, EntreLinhas = 88;
            double largura = LarguraConteudo, coluna = largura / TabelasExplicadas.Colunas, caixa = Math.Min(coluna - 12, 170);
            var desenho = new Canvas { Width = largura, Height = EntreLinhas * (TabelasExplicadas.Linhas - 1) + AlturaCaixa, HorizontalAlignment = HorizontalAlignment.Left };
            Point Centro(string t)
            {
                var l = TabelasExplicadas.Todas[t];
                return new Point(caixa / 2 + l.Coluna * (largura - caixa) / (TabelasExplicadas.Colunas - 1), AlturaCaixa / 2 + l.Linha * EntreLinhas);
            }
            var tabelas = bd.Tabelas.Where(t => TabelasExplicadas.Todas.ContainsKey(t.Nome)).ToList();
            var ligacoes = bd.Ligacoes.Where(l => TabelasExplicadas.Todas.ContainsKey(l.De) && TabelasExplicadas.Todas.ContainsKey(l.Para)).ToList();

            foreach (var l in ligacoes)
            {
                Point a = Centro(l.De), b = Centro(l.Para);
                desenho.Children.Add(new Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = Res("LinhaForte"), StrokeThickness = 2 });
            }
            // Por cima das outras, as da tabela escolhida: pintam-se a partir dela.
            var acesas = new Canvas();
            desenho.Children.Add(acesas);

            var nome = Texto("", 18, "Texto", FontWeights.SemiBold, true);
            nome.Foreground = Brushes.White;
            var frase = Texto("", 16, "Texto");
            frase.Margin = new Thickness(0, 6, 0, 0);
            var guarda = Texto("", 14, "TextoSuave");
            guarda.Margin = new Thickness(0, 10, 0, 0);
            var ligada = Texto("", 14, "TextoSuave");
            ligada.Margin = new Thickness(0, 4, 0, 0);
            var ficha = new StackPanel { MinHeight = 124, Margin = new Thickness(0, 26, 0, 28), Children = { nome, frase, guarda, ligada } };
            AutomationProperties.SetLiveSetting(nome, AutomationLiveSetting.Polite);

            var botoes = new Dictionary<string, Button>();
            void Escolher(string qual, bool animar)
            {
                var vizinhas = bd.LigadasA(qual).ToList();
                foreach (var kv in botoes)
                {
                    bool e = kv.Key == qual, v = vizinhas.Contains(kv.Key);
                    kv.Value.Background = Res(e ? "Destaque" : v ? "DestaqueFundo" : "Cartao");
                    kv.Value.BorderBrush = Res(e || v ? "Destaque" : "LinhaForte");
                    kv.Value.Foreground = Res(e ? "SobreDestaque" : v ? "Texto" : "TextoSuave");
                    AutomationProperties.SetItemStatus(kv.Value, e ? "Escolhida" : v ? "Ligada à escolhida" : "");
                }
                acesas.Children.Clear();
                foreach (var l in ligacoes.Where(l => l.De == qual || l.Para == qual))
                {
                    Point a = Centro(qual), b = Centro(l.De == qual ? l.Para : l.De);
                    var linha = new Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = Res("Destaque"), StrokeThickness = 3 };
                    acesas.Children.Add(linha);
                    if (!animar || !Anim.Ligadas) continue;
                    double comprimento = (b - a).Length / 3;
                    linha.StrokeDashArray = new DoubleCollection { comprimento, comprimento };
                    linha.StrokeDashOffset = comprimento;
                    Anim.Para(linha, Shape.StrokeDashOffsetProperty, 0, 420);
                }
                nome.Text = TabelasExplicadas.Nome(qual);
                frase.Text = TabelasExplicadas.Todas[qual].Frase;
                guarda.Text = "Guarda: " + string.Join(", ", tabelas.First(t => t.Nome == qual).Campos) + ".";
                ligada.Text = vizinhas.Count == 0 ? "Não está ligada a nenhuma outra." : "Ligada a: " + string.Join(", ", vizinhas.Select(TabelasExplicadas.Nome)) + ".";
                // O leitor de ecrã diz tudo de uma vez.
                AutomationProperties.SetName(nome, nome.Text + ". " + frase.Text + " " + guarda.Text + " " + ligada.Text);
                if (animar) Anim.Entrar(ficha, 0, 8, 200);
            }

            // A ordem do Tab é a da leitura: linha a linha.
            foreach (var t in tabelas.OrderBy(t => TabelasExplicadas.Todas[t.Nome].Linha).ThenBy(t => TabelasExplicadas.Todas[t.Nome].Coluna))
            {
                var c = Centro(t.Nome);
                var b = new Button
                {
                    Style = (Style)FindResource("TabelaBd"), Width = caixa, Height = AlturaCaixa,
                    Content = new TextBlock { Text = TabelasExplicadas.Nome(t.Nome), FontSize = 12, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                };
                AutomationProperties.SetName(b, "Tabela " + TabelasExplicadas.Nome(t.Nome));
                AutomationProperties.SetHelpText(b, TabelasExplicadas.Todas[t.Nome].Frase);
                Canvas.SetLeft(b, c.X - caixa / 2);
                Canvas.SetTop(b, c.Y - AlturaCaixa / 2);
                b.Click += (s, e) =>
                {
                    Escolher(t.Nome, true);
                    UIElementAutomationPeer.CreatePeerForElement(nome)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
                };
                botoes[t.Nome] = b;
                desenho.Children.Add(b);
            }
            string primeira = botoes.ContainsKey("linhas") ? "linhas" : botoes.Keys.First();
            Escolher(primeira, false);
            _cenaEntra = animar => { if (animar) Escolher(primeira, true); };
            var dica = Texto("Carrega numa tabela para veres o que guarda e a que outras está ligada.", 14, "TextoSuave");
            dica.Margin = new Thickness(0, -12, 0, 20);
            return new StackPanel { Children = { dica, desenho, ficha } };
        }

        // ---------- Apresentação ----------

        private FrameworkElement CenaPalco()
        {
            var p = _catalog.FindInicio("apresentar");
            if (p == null || !ProjectActions.Exists(p, _repo.Root)) return null;

            var marca = new Border { Width = 64, Height = 64, CornerRadius = new CornerRadius(16), Background = Brushes.White, Child = new MarcaP { Width = 46, Height = 46 } };
            var titulo = Texto("BussTrack", 40, "Texto", FontWeights.SemiBold, true);
            titulo.Foreground = Brushes.White;
            titulo.Margin = new Thickness(20, 0, 0, 0);
            titulo.VerticalAlignment = VerticalAlignment.Center;
            var cimo = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { marca, titulo } };
            var comecar = BotaoInicio("player-play", "Começar a apresentação", "Abre em ecrã inteiro, dentro do Hub", true, () => AbrirInicio("apresentar", "a apresentação"));
            comecar.HorizontalAlignment = HorizontalAlignment.Center;
            comecar.Margin = new Thickness(0, 30, 0, 0);
            var ajuda = Texto("Setas para mudar de slide, Esc para voltar ao Hub.", 14, "TextoSuave");
            ajuda.HorizontalAlignment = HorizontalAlignment.Center;
            ajuda.Margin = new Thickness(0, 14, 0, 0);
            var tela = new Border
            {
                Background = FaixaMarca(), BorderBrush = Res("LinhaForte"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
                Margin = new Thickness(90, 28, 90, 44),
                Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { cimo, comecar, ajuda } },
            };

            // O chão do palco, com a luz que vem da tela.
            var chao = new Rectangle
            {
                Height = 44, VerticalAlignment = VerticalAlignment.Bottom,
                Fill = new LinearGradientBrush(Color.FromRgb(0x14, 0x33, 0x4D), Color.FromRgb(0x08, 0x10, 0x1D), 90),
            };
            var cortinas = new Grid { IsHitTestVisible = false };
            var lados = new[] { Cortina(HorizontalAlignment.Left), Cortina(HorizontalAlignment.Right) };
            foreach (var c in lados) cortinas.Children.Add(c);

            var palco = new Grid { Height = 340, Children = { chao, tela, cortinas } };
            bool? abrir = null; // como a cortina se abre; null enquanto ninguém a mandou abrir
            void Abrir(bool animar)
            {
                if (palco.ActualWidth <= 0) return; // ainda sem medidas: abre-se quando as tiver
                foreach (var c in lados)
                {
                    // Aberta, fica uma dobra de cada lado.
                    double sai = (c.HorizontalAlignment == HorizontalAlignment.Left ? -1 : 1) * (palco.ActualWidth / 2 - 64);
                    var t = new TranslateTransform(animar ? 0 : sai, 0);
                    c.RenderTransform = t;
                    if (animar) Anim.Para(t, TranslateTransform.XProperty, sai, 850, 220);
                }
                abrir = false; // daqui em diante só acompanha o tamanho da janela
            }
            palco.SizeChanged += (s, e) =>
            {
                palco.Clip = new RectangleGeometry(new Rect(e.NewSize), 14, 14);
                foreach (var c in lados) c.Width = e.NewSize.Width / 2 + 1;
                if (abrir.HasValue && e.WidthChanged) Abrir(abrir.Value);
            };
            _cenaEntra = animar => { abrir = animar; Abrir(animar); };
            return new Border { Background = new SolidColorBrush(Color.FromRgb(0x06, 0x0C, 0x17)), CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 0, 0, 24), Child = palco };
        }

        /// <summary>Metade da cortina, com as dobras.</summary>
        private static Rectangle Cortina(HorizontalAlignment lado)
        {
            var dobras = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(32, 0), SpreadMethod = GradientSpreadMethod.Reflect };
            dobras.GradientStops.Add(new GradientStop(Color.FromRgb(0x0A, 0x4A, 0x6E), 0));
            dobras.GradientStops.Add(new GradientStop(Color.FromRgb(0x07, 0x2B, 0x44), 0.7));
            dobras.GradientStops.Add(new GradientStop(Color.FromRgb(0x05, 0x1D, 0x30), 1));
            dobras.Freeze();
            return new Rectangle { HorizontalAlignment = lado, Fill = dobras };
        }
    }
}

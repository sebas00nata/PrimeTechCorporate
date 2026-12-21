using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;
using TextSearch = PrimeTechHub.Core.TextSearch;

namespace PrimeTechHub
{
    /// <summary>O que se vê: Início, separadores, fichas, glossário e procura. Tudo feito em código, sem nada a correr em ciclo.</summary>
    public partial class MainWindow
    {
        private static readonly string[] GroupOrder = { "Sites", "App", "Base de dados", "Apresentação e guiões", "Documentação", "Empresa" };

        private static readonly Dictionary<string, (string Icone, string Frase)> Grupos = new Dictionary<string, (string, string)>
        {
            ["Sites"] = ("world", "Os dois sites do projeto, tal como qualquer pessoa os vê na internet."),
            ["App"] = ("device-mobile", "A aplicação de telemóvel do BussTrack."),
            ["Base de dados"] = ("database", "Onde ficam guardados os horários, as paragens e as contas."),
            ["Apresentação e guiões"] = ("presentation", "O que mostramos e o que dizemos no dia da prova."),
            ["Empresa"] = ("briefcase", "O material da PrimeTech para mostrar e imprimir, e os documentos de negócio guardados neste PC."),
            ["Documentação"] = ("book", "Guias e notas para perceber o projeto."),
        };

        // ---------- Peças pequenas ----------

        private Brush Res(string key) => (Brush)FindResource(key);

        // Cores da marca PrimeTech (guia do logótipo): azul-rota e azul-céu.
        private static readonly Color AzulRota = Color.FromRgb(0x00, 0x96, 0xC7);
        private static readonly Color AzulCeu = Color.FromRgb(0x38, 0xBD, 0xF8);

        /// <summary>Fundo das faixas da área do CEO: um gradiente parado do azul da marca para a cor dos cartões.</summary>
        private Brush FaixaMarca()
        {
            var cartao = ((SolidColorBrush)Res("Cartao")).Color;
            var b = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop(Color.FromRgb(0x0C, 0x3A, 0x58), 0),
                    new GradientStop(Color.FromRgb(0x10, 0x26, 0x40), 0.45),
                    new GradientStop(cartao, 1),
                },
            };
            b.Freeze();
            return b;
        }

        /// <summary>O gradiente da marca (azul-rota → azul-céu), para o círculo das iniciais e realces pequenos.</summary>
        private static Brush GradienteMarca()
        {
            var b = new LinearGradientBrush(AzulRota, AzulCeu, new Point(0, 1), new Point(1, 0));
            b.Freeze();
            return b;
        }

        private TextBlock Texto(string t, double size = 14, string cor = "Texto", FontWeight? peso = null, bool titulo = false)
        {
            var tb = new TextBlock
            {
                Text = t ?? "",
                FontSize = size,
                Foreground = Res(cor),
                TextWrapping = TextWrapping.Wrap,
            };
            if (peso.HasValue) tb.FontWeight = peso.Value;
            if (titulo) tb.FontFamily = (FontFamily)FindResource("Titulos");
            return tb;
        }

        private IconeVetor Icone(string nome, double tamanho = 18, string cor = "Destaque") => new IconeVetor
        {
            Nome = nome,
            Tamanho = tamanho,
            Foreground = Res(cor),
        };

        /// <summary>Quadrado arredondado com um ícone, usado nos cartões e nas fichas.</summary>
        private Border QuadradoIcone(string glifo, double lado = 44, double size = 24) => new Border
        {
            Width = lado,
            Height = lado,
            CornerRadius = new CornerRadius(lado / 4),
            Background = Res("DestaqueFundo"),
            Child = Icone(glifo, size),
        };

        private TextBlock Etiqueta(string t) => new TextBlock
        {
            Text = t.ToUpperInvariant(),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = Res("Destaque"),
        };

        private FrameworkElement CabecalhoVista(string etiqueta, string titulo, string frase, string glifo = null)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 28) };
            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            if (glifo != null)
            {
                var q = QuadradoIcone(glifo, 52, 24);
                q.Margin = new Thickness(0, 0, 18, 0);
                linha.Children.Add(q);
            }
            var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (etiqueta != null) textos.Children.Add(Etiqueta(etiqueta));
            var t = Texto(titulo, 34, "Texto", FontWeights.SemiBold, true);
            t.Foreground = Brushes.White;
            t.Margin = new Thickness(0, etiqueta != null ? 4 : 0, 0, 0);
            textos.Children.Add(t);
            linha.Children.Add(textos);
            sp.Children.Add(linha);
            if (!string.IsNullOrEmpty(frase))
            {
                var f = Texto(frase, 17, "TextoSuave");
                f.Margin = new Thickness(0, 12, 0, 0);
                f.MaxWidth = 820;
                f.HorizontalAlignment = HorizontalAlignment.Left;
                sp.Children.Add(f);
            }
            return sp;
        }

        private FrameworkElement TituloSecao(string t, string detalhe = null)
        {
            var dp = new DockPanel { Margin = new Thickness(0, 44, 0, 16), LastChildFill = true };
            if (detalhe != null)
            {
                var d = Texto(detalhe, 13, "TextoSuave");
                d.VerticalAlignment = VerticalAlignment.Bottom;
                DockPanel.SetDock(d, Dock.Right);
                dp.Children.Add(d);
            }
            var tt = Texto(t, 21, "Texto", FontWeights.SemiBold, true);
            tt.Foreground = Brushes.White;
            dp.Children.Add(tt);
            return dp;
        }

        /// <summary>Quantas colunas de cartões cabem na largura disponível.</summary>
        private int Colunas(double larguraMinima)
        {
            double w = Math.Min(Rolagem.ActualWidth > 0 ? Rolagem.ActualWidth : ActualWidth, Vista.MaxWidth) - Vista.Padding.Left - Vista.Padding.Right;
            return Math.Max(1, (int)(w / larguraMinima));
        }

        private UniformGrid Grelha(int colunas) => new UniformGrid { Columns = colunas, Margin = new Thickness(-8, 0, -8, 0) };

        /// <summary>Faz entrar os filhos um a seguir ao outro (só os primeiros, para não pesar).</summary>
        private static void Escalonar(Panel p, int inicioMs = 60)
        {
            int i = 0;
            foreach (UIElement c in p.Children)
            {
                if (i >= 8) break; // os restantes aparecem logo: a entrada toda fica abaixo de meio segundo
                Anim.Entrar(c, inicioMs + i * 20, 10, 220);
                i++;
            }
        }

        /// <summary>
        /// Cartão que reage ao rato (contorno azul e sobe um pouco) e abre <paramref name="aoCarregar"/>.
        /// É um botão (com o aspeto de cartão): funciona com o teclado (Tab, Enter) e com leitores de ecrã.
        /// </summary>
        private Button CartaoInterativo(UIElement conteudo, Action aoCarregar, string nomeAcessivel, double padding = 22)
        {
            var fundo = new SolidColorBrush(((SolidColorBrush)Res("Cartao")).Color);
            var contorno = new SolidColorBrush(((SolidColorBrush)Res("Linha")).Color);
            var sobe = new TranslateTransform();
            var borda = new Border
            {
                Background = fundo,
                BorderBrush = contorno,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(padding),
                Child = conteudo,
            };
            var card = new Button
            {
                Template = (ControlTemplate)FindResource("ModeloSimples"),
                Content = borda,
                Margin = new Thickness(8),
                Foreground = Res("Texto"),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                FocusVisualStyle = null,
                RenderTransform = sobe,
            };
            System.Windows.Automation.AutomationProperties.SetName(card, nomeAcessivel);
            var azul = ((SolidColorBrush)Res("Destaque")).Color;
            var hover = ((SolidColorBrush)Res("CartaoHover")).Color;
            var normalFundo = fundo.Color;
            var normalContorno = contorno.Color;
            void Acender(bool on)
            {
                Anim.Cor(contorno, on ? azul : normalContorno);
                Anim.Cor(fundo, on ? hover : normalFundo);
                Anim.Para(sobe, TranslateTransform.YProperty, on ? -3 : 0, 160);
            }
            card.MouseEnter += (s, e) => Acender(true);
            card.MouseLeave += (s, e) => Acender(false);
            card.GotKeyboardFocus += (s, e) => Acender(true);
            card.LostKeyboardFocus += (s, e) => Acender(false);
            // Só o clique no próprio cartão: os botões lá dentro tratam o seu clique e não o deixam subir.
            card.Click += (s, e) => { if (e.OriginalSource == card) aoCarregar(); };
            return card;
        }

        private static string IconeDoGrupo(Project p) =>
            Grupos.TryGetValue(p.Grupo ?? "", out var g) ? g.Icone : p.Tipo == "site" ? "world" : "file-text";

        private static string IconeDaAcao(ActionKind k)
        {
            switch (k)
            {
                case ActionKind.Browser: return "world";
                case ActionKind.Viewer: return "book";
                case ActionKind.Shell: return "external-link";
                case ActionKind.Folder: return "folder-open";
                default: return "code";
            }
        }

        private static string DicaDaAcao(ProjectAction a)
        {
            switch (a.Kind)
            {
                case ActionKind.VsCode: return "Abre o código no VS Code";
                case ActionKind.VisualStudio: return "Abre o projeto no Visual Studio";
                case ActionKind.Browser: return "Abre no browser: " + a.Alvo;
                case ActionKind.Viewer: return "Abre aqui, dentro do Hub";
                case ActionKind.Shell: return "Abre no programa do Windows para este ficheiro";
                default: return "Abre a pasta no Explorador";
            }
        }

        private Button BotaoAcao(Project p, ProjectAction a, bool existe, bool grande = false)
        {
            var conteudo = new StackPanel { Orientation = Orientation.Horizontal };
            var ic = Icone(IconeDaAcao(a.Kind), 18, a.Principal ? "Fundo" : "TextoSuave");
            if (a.Principal) ic.Foreground = new SolidColorBrush(Color.FromRgb(0x06, 0x11, 0x1F));
            ic.Margin = new Thickness(0, 0, 9, 0);
            conteudo.Children.Add(ic);
            conteudo.Children.Add(new TextBlock { Text = a.Rotulo, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button
            {
                Content = conteudo,
                Style = (Style)FindResource(a.Principal ? "BotaoPrincipal" : "BotaoSecundario"),
                IsEnabled = existe || a.Kind == ActionKind.Browser,
                ToolTip = DicaDaAcao(a),
            };
            if (grande) { b.FontSize = 15; b.Padding = new Thickness(22, 12, 22, 12); }
            else { b.Padding = new Thickness(14, 8, 14, 8); b.FontSize = 13.5; }
            System.Windows.Automation.AutomationProperties.SetName(b, a.Rotulo + " · " + p.Nome);
            // O botão marca o clique como tratado, por isso não abre também a ficha do cartão por baixo.
            b.Click += async (s, e) => { e.Handled = true; await RunAsync(p, a); };
            return b;
        }

        private bool TemVs => _tools.VisualStudio != null;

        // ---------- Cartão de projeto ----------

        private Button CartaoProjeto(Project p)
        {
            bool existe = ProjectActions.Exists(p, _repo.Root);
            var acoes = ProjectActions.For(p, _repo.Root, TemVs, _settings.Programador);

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var topo = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
            var mais = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            mais.Children.Add(Texto("Saber mais", 13, "TextoSuave"));
            var seta = Icone("arrow-right", 16, "TextoSuave");
            seta.Margin = new Thickness(6, 1, 0, 0);
            mais.Children.Add(seta);
            DockPanel.SetDock(mais, Dock.Right);
            topo.Children.Add(mais);
            topo.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { QuadradoIcone(IconeDoGrupo(p)) },
            });
            grid.Children.Add(topo);

            var meio = new StackPanel();
            var nome = Texto(p.Nome, 19, "Texto", FontWeights.SemiBold, true);
            nome.Foreground = Brushes.White;
            meio.Children.Add(nome);
            var desc = Texto(p.Descricao, 14.5, "TextoSuave");
            desc.Margin = new Thickness(0, 6, 0, 0);
            meio.Children.Add(desc);
            if (!existe)
            {
                var aviso = Texto("Não está nesta cópia (" + p.Caminho + ").", 13, "Aviso");
                aviso.Margin = new Thickness(0, 10, 0, 0);
                meio.Children.Add(aviso);
            }
            Grid.SetRow(meio, 1);
            grid.Children.Add(meio);

            var botoes = new WrapPanel { Margin = new Thickness(0, 18, 0, -10) };
            foreach (var a in acoes) botoes.Children.Add(BotaoAcao(p, a, existe));
            Grid.SetRow(botoes, 2);
            grid.Children.Add(botoes);

            var card = CartaoInterativo(grid, () => AbrirFicha(p), "Ficha · " + p.Nome);
            card.MinHeight = 236;
            // "Saber mais" fica azul quando o rato está por cima do cartão.
            card.MouseEnter += (s, e) => { foreach (var tb in mais.Children.OfType<TextBlock>()) tb.Foreground = Res("Destaque"); seta.Foreground = Res("Destaque"); };
            card.MouseLeave += (s, e) => { foreach (var tb in mais.Children.OfType<TextBlock>()) tb.Foreground = Res("TextoSuave"); seta.Foreground = Res("TextoSuave"); };
            return card;
        }

        private UniformGrid GrelhaDeProjetos(IEnumerable<Project> projetos)
        {
            var g = Grelha(Colunas(380));
            foreach (var p in projetos) g.Children.Add(CartaoProjeto(p));
            return g;
        }

        // ---------- Início ----------

        private FrameworkElement VistaInicio()
        {
            var root = new StackPanel();

            // Boas-vindas
            var ola = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            ola.Children.Add(Etiqueta("Bem-vindo ao PrimeTech Hub"));
            var titulo = Texto("O BussTrack, num só sítio", 44, "Texto", FontWeights.SemiBold, true);
            titulo.Foreground = Brushes.White;
            titulo.Margin = new Thickness(0, 8, 0, 0);
            ola.Children.Add(titulo);
            var frase = Texto("Os autocarros de Samora Correia e arredores no telemóvel: linhas, paragens, horários e mapa. " +
                              "Aqui estão os sites, a app, a apresentação e toda a documentação da PAP, a um clique.", 18, "TextoSuave");
            frase.MaxWidth = 860;
            frase.HorizontalAlignment = HorizontalAlignment.Left;
            frase.Margin = new Thickness(0, 14, 0, 0);
            frase.LineHeight = 28;
            ola.Children.Add(frase);
            root.Children.Add(ola);

            // Três botões grandes
            var tiles = Grelha(Colunas(330) >= 3 ? 3 : 1);
            tiles.Margin = new Thickness(-8, 30, -8, 0);
            tiles.Children.Add(Tile("player-play", "Apresentar a PAP", "Abre a apresentação em ecrã inteiro, dentro do Hub.", true,
                () => AbrirInicio("apresentar", "a apresentação")));
            tiles.Children.Add(Tile("world", "Ver os sites", "Os dois sites, tal como estão na internet.", false,
                () => IrPara("Sites")));
            tiles.Children.Add(Tile("school", "Perceber o projeto", "O projeto em 5 minutos, sem termos técnicos.", false,
                () => AbrirInicio("perceber", "o guia rápido")));
            root.Children.Add(tiles);
            Escalonar(tiles, 80);

            // Esta semana (só com conta CEO): contagem, próximos eventos e tarefas a acabar
            if (_conta != EstadoConta.SemConta) root.Children.Add(BlocoEstaSemana());

            // Em que ponto estamos
            if (_estado.Linhas.Count > 0)
            {
                root.Children.Add(TituloSecao("Em que ponto estamos", _estado.Atualizado));
                root.Children.Add(PainelEstado());
            }

            // Em destaque
            var destaque = _catalog.Projetos.Where(p => p.Destaque).ToList();
            if (destaque.Count > 0)
            {
                root.Children.Add(TituloSecao("Em destaque"));
                root.Children.Add(GrelhaDeProjetos(destaque));
            }
            return root;
        }

        private void AbrirInicio(string acao, string oQue)
        {
            var p = _catalog.FindInicio(acao);
            var a = p == null ? null : ProjectActions.For(p, _repo.Root, TemVs, false).FirstOrDefault();
            if (a == null || !ProjectActions.Exists(p, _repo.Root))
            {
                Mensagem("Não encontrei " + oQue + " nesta cópia do projeto.");
                return;
            }
            _ = RunAsync(p, a);
        }

        private Button Tile(string glifo, string titulo, string texto, bool principal, Action acao)
        {
            var sp = new StackPanel();
            var q = new Border
            {
                Width = 56,
                Height = 56,
                CornerRadius = new CornerRadius(16),
                Background = principal ? Res("Destaque") : Res("DestaqueFundo"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = Icone(glifo, 28, principal ? "Fundo" : "Destaque"),
            };
            sp.Children.Add(q);
            var t = Texto(titulo, 22, "Texto", FontWeights.SemiBold, true);
            t.Foreground = Brushes.White;
            t.Margin = new Thickness(0, 22, 0, 6);
            sp.Children.Add(t);
            sp.Children.Add(Texto(texto, 15, "TextoSuave"));
            var card = CartaoInterativo(sp, acao, titulo, 26);
            card.MinHeight = 200;
            return card;
        }

        private FrameworkElement PainelEstado()
        {
            var caixa = new Border
            {
                Background = Res("Cartao"),
                BorderBrush = Res("Linha"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(26, 24, 26, 18),
            };
            var sp = new StackPanel();

            int feito = _estado.Count(StatusLevel.Feito), curso = _estado.Count(StatusLevel.EmCurso), falta = _estado.Count(StatusLevel.PorFazer);

            // Resumo: três contadores
            var resumo = new StackPanel { Orientation = Orientation.Horizontal };
            resumo.Children.Add(Contador(feito, feito == 1 ? "parte feita" : "partes feitas", "Verde"));
            resumo.Children.Add(Contador(curso, "em curso", "Amarelo"));
            resumo.Children.Add(Contador(falta, "por fazer", "Cinza"));
            sp.Children.Add(resumo);

            // Barra dividida pelas três partes (cresce ao entrar)
            var barra = new Grid { Height = 10, Margin = new Thickness(0, 18, 0, 22), ClipToBounds = true };
            var fundoBarra = new Border { Background = Res("Linha"), CornerRadius = new CornerRadius(5) };
            barra.Children.Add(fundoBarra);
            var partes = new Grid();
            int col = 0;
            foreach (var (n, cor) in new[] { (feito, "Verde"), (curso, "Amarelo"), (falta, "Cinza") })
            {
                partes.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(n, 0.0001), GridUnitType.Star) });
                var seg = new Border { Background = Res(cor), Margin = new Thickness(0, 0, n > 0 ? 3 : 0, 0) };
                Grid.SetColumn(seg, col++);
                partes.Children.Add(seg);
            }
            // Pontas redondas: recorta a barra com um retângulo arredondado do tamanho dela.
            partes.SizeChanged += (s, e) => partes.Clip = new RectangleGeometry(new Rect(e.NewSize), 5, 5);
            var escala = new ScaleTransform(1, 1);
            partes.RenderTransform = escala;
            barra.Children.Add(partes);
            if (Anim.Ligadas) { escala.ScaleX = 0; Anim.Para(escala, ScaleTransform.ScaleXProperty, 1, 250); }
            sp.Children.Add(barra);

            // Lista das partes, em duas colunas
            var lista = new UniformGrid { Columns = Colunas(560) >= 2 ? 2 : 1 };
            foreach (var l in _estado.Linhas) lista.Children.Add(LinhaEstado(l));
            sp.Children.Add(lista);

            caixa.Child = sp;
            return caixa;
        }

        private FrameworkElement Contador(int n, string rotulo, string cor)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 36, 0) };
            var bola = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = Res(cor), VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(bola);
            var num = Texto(n.ToString(), 26, "Texto", FontWeights.SemiBold, true);
            num.Foreground = Brushes.White;
            if (_animarNumeros) Anim.Contar(num, n);
            num.Margin = new Thickness(10, 0, 8, 0);
            num.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(num);
            var r = Texto(rotulo, 15, "TextoSuave");
            r.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(r);
            return sp;
        }

        private FrameworkElement LinhaEstado(StatusRow l)
        {
            string cor = l.Nivel == StatusLevel.Feito ? "Verde" : l.Nivel == StatusLevel.EmCurso ? "Amarelo" : "Cinza";
            var g = new Grid { Margin = new Thickness(0, 0, 24, 14) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var bola = new Border
            {
                Width = 9, Height = 9, CornerRadius = new CornerRadius(4.5), Background = Res(cor),
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 7, 14, 0),
            };
            g.Children.Add(bola);
            var sp = new StackPanel();
            var parte = Texto(l.Parte, 15, "Texto", FontWeights.SemiBold);
            sp.Children.Add(parte);
            var sub = Texto(l.Estado + (string.IsNullOrEmpty(l.Notas) ? "" : " · " + l.Notas), 13.5, "TextoSuave");
            sub.Margin = new Thickness(0, 2, 0, 0);
            sp.Children.Add(sub);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            return g;
        }

        // ---------- Separador de um grupo ----------

        private FrameworkElement VistaGrupo(string grupo)
        {
            var root = new StackPanel();
            Grupos.TryGetValue(grupo, out var info);
            root.Children.Add(CabecalhoVista(null, grupo, info.Frase, info.Icone ?? "file-text"));
            var projetos = _catalog.Projetos.Where(p => p.Grupo == grupo).ToList();
            if (projetos.Count == 0)
            {
                root.Children.Add(Texto("Ainda não há nada aqui.", 16, "TextoSuave"));
                return root;
            }
            var g = GrelhaDeProjetos(projetos);
            root.Children.Add(g);
            Escalonar(g);
            // Na Empresa, por baixo do material público, os documentos privados deste PC.
            if (grupo == "Empresa") root.Children.Add(BlocoPrivados());
            return root;
        }

        // ---------- Ficha de um projeto ----------

        private FrameworkElement VistaFicha(Project p)
        {
            bool existe = ProjectActions.Exists(p, _repo.Root);
            var acoes = ProjectActions.For(p, _repo.Root, TemVs, _settings.Programador);
            var root = new StackPanel();

            // Voltar
            string onde = NomeSeparador(_separador);
            var voltar = new Button { Style = (Style)FindResource("BotaoTexto"), Margin = new Thickness(-10, -12, 0, 18), HorizontalAlignment = HorizontalAlignment.Left };
            var vsp = new StackPanel { Orientation = Orientation.Horizontal };
            var vic = Icone("arrow-left", 18, "TextoSuave");
            vic.ClearValue(IconeVetor.ForegroundProperty); // herda a cor do botão
            vic.Margin = new Thickness(0, 0, 10, 0);
            vsp.Children.Add(vic);
            vsp.Children.Add(new TextBlock { Text = _separador == Conta ? "Voltar à minha conta" : "Voltar a " + onde, FontSize = 14.5 });
            voltar.Content = vsp;
            voltar.ToolTip = "Voltar (Esc)";
            voltar.Click += (s, e) => FecharFicha();
            root.Children.Add(voltar);

            root.Children.Add(CabecalhoVista(p.Grupo, p.Nome, p.Descricao, IconeDoGrupo(p)));

            // Botões grandes
            var botoes = new WrapPanel { Margin = new Thickness(0, -6, 0, 0) };
            foreach (var a in acoes) botoes.Children.Add(BotaoAcao(p, a, existe, grande: true));
            if (acoes.Count == 0)
                botoes.Children.Add(Texto("Este projeto não tem nada para abrir no modo simples. Liga o modo programador para ver o código.", 14, "TextoSuave"));
            root.Children.Add(botoes);
            if (!existe)
            {
                var aviso = Texto("Não está nesta cópia do projeto (" + p.Caminho + ").", 14, "Aviso");
                aviso.Margin = new Thickness(0, 4, 0, 0);
                root.Children.Add(aviso);
            }

            // Corpo: texto à esquerda, passos à direita
            var corpo = new Grid { Margin = new Thickness(0, 36, 0, 0) };
            bool duas = Colunas(520) >= 2;
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
            if (duas)
            {
                corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
                corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            var esquerda = new StackPanel();
            var oQue = string.IsNullOrWhiteSpace(p.OQueE) ? p.Descricao : p.OQueE;
            if (!string.IsNullOrWhiteSpace(oQue)) esquerda.Children.Add(Bloco("O que é", oQue));
            if (!string.IsNullOrWhiteSpace(p.ParaQueServe)) esquerda.Children.Add(Bloco("Para que serve", p.ParaQueServe));
            if (_settings.Programador) esquerda.Children.Add(BlocoProgramador(p));
            corpo.Children.Add(esquerda);

            if (p.ComoUsar.Count > 0)
            {
                var passos = PainelPassos(p.ComoUsar);
                if (duas) Grid.SetColumn(passos, 2);
                else { corpo.RowDefinitions.Add(new RowDefinition()); corpo.RowDefinitions.Add(new RowDefinition()); Grid.SetRow(passos, 1); passos.Margin = new Thickness(0, 8, 0, 0); }
                corpo.Children.Add(passos);
                Anim.Entrar(passos, 120, 10, 240);
            }
            root.Children.Add(corpo);
            return root;
        }

        private FrameworkElement Bloco(string titulo, string texto)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 30) };
            sp.Children.Add(Etiqueta(titulo));
            var t = Texto(texto, 18, "Texto");
            t.LineHeight = 29;
            t.Margin = new Thickness(0, 10, 0, 0);
            sp.Children.Add(t);
            return sp;
        }

        private FrameworkElement BlocoProgramador(Project p)
        {
            var b = new Border
            {
                Background = Res("FundoAlto"),
                BorderBrush = Res("Linha"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 14),
            };
            var sp = new StackPanel();
            var topo = new StackPanel { Orientation = Orientation.Horizontal };
            topo.Children.Add(Icone("code", 18));
            var t = Etiqueta("Para programadores");
            t.Margin = new Thickness(10, 0, 0, 0);
            topo.Children.Add(t);
            sp.Children.Add(topo);
            var caminho = Texto("Pasta: " + p.Caminho + (string.IsNullOrEmpty(p.Abrir) ? "" : "   ·   Projeto: " + p.Abrir), 14, "TextoSuave");
            caminho.FontFamily = new FontFamily("Cascadia Mono, Consolas");
            caminho.Margin = new Thickness(0, 10, 0, 0);
            sp.Children.Add(caminho);
            b.Child = sp;
            return b;
        }

        private FrameworkElement PainelPassos(List<string> passos)
        {
            var caixa = new Border
            {
                Background = Res("Cartao"),
                BorderBrush = Res("Linha"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(26, 22, 26, 10),
                VerticalAlignment = VerticalAlignment.Top,
            };
            var sp = new StackPanel();
            sp.Children.Add(Etiqueta("Como se vê"));
            int n = 1;
            foreach (var passo in passos)
            {
                var g = new Grid { Margin = new Thickness(0, 16, 0, 12) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var num = new Border
                {
                    Width = 30, Height = 30, CornerRadius = new CornerRadius(15),
                    Background = Res("DestaqueFundo"), BorderBrush = Res("Destaque"), BorderThickness = new Thickness(1),
                    VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 16, 0),
                    Child = new TextBlock { Text = (n++).ToString(), Foreground = Res("Destaque"), FontWeight = FontWeights.SemiBold,
                                            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                                            Margin = new Thickness(0, -2, 0, 0) },
                };
                g.Children.Add(num);
                var t = Texto(passo, 16, "Texto");
                t.LineHeight = 25;
                t.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(t, 1);
                g.Children.Add(t);
                sp.Children.Add(g);
            }
            caixa.Child = sp;
            return caixa;
        }

        // ---------- Glossário ----------

        private FrameworkElement VistaGlossario()
        {
            var root = new StackPanel();
            root.Children.Add(CabecalhoVista(null, "Glossário",
                "As palavras técnicas do projeto, explicadas de forma simples. Para encontrar uma, escreve-a em «Procurar», lá em cima.", "vocabulary"));
            var g = GrelhaDeTermos(_glossario);
            root.Children.Add(g);
            Escalonar(g);
            return root;
        }

        private UniformGrid GrelhaDeTermos(IEnumerable<GlossaryTerm> termos)
        {
            var g = Grelha(Colunas(440) >= 2 ? 2 : 1);
            foreach (var t in termos) g.Children.Add(CartaoTermo(t));
            return g;
        }

        private FrameworkElement CartaoTermo(GlossaryTerm t)
        {
            var sp = new StackPanel();
            var nome = Texto(t.Termo, 19, "Texto", FontWeights.SemiBold, true);
            nome.Foreground = Brushes.White;
            sp.Children.Add(nome);
            var e = Texto(t.Explicacao, 15.5, "Texto");
            e.Margin = new Thickness(0, 8, 0, 0);
            e.LineHeight = 24;
            e.Foreground = new SolidColorBrush(Color.FromRgb(0xC9, 0xD4, 0xE6));
            sp.Children.Add(e);
            if (!string.IsNullOrWhiteSpace(t.Exemplo))
            {
                var ex = Texto("Exemplo: " + t.Exemplo, 14, "TextoSuave");
                ex.FontStyle = FontStyles.Italic;
                ex.Margin = new Thickness(0, 10, 0, 0);
                sp.Children.Add(ex);
            }
            return new Border
            {
                Background = Res("Cartao"),
                BorderBrush = Res("Linha"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 18, 22, 20),
                Margin = new Thickness(8),
                Child = sp,
            };
        }

        // ---------- Procura ----------

        private FrameworkElement VistaProcura(string q)
        {
            var root = new StackPanel();
            root.Children.Add(CabecalhoVista(null, "Resultados para «" + q.Trim() + "»", null, "search"));

            var projetos = _catalog.Projetos.Where(p => TextSearch.Matches(q, p.Nome, p.Descricao, p.Grupo, p.OQueE, p.ParaQueServe)).ToList();
            var termos = _glossario.Where(t => Glossary.Matches(t, q)).ToList();

            if (projetos.Count == 0 && termos.Count == 0)
            {
                var vazio = new StackPanel { Margin = new Thickness(0, 20, 0, 0) };
                vazio.Children.Add(Texto("Não encontrei nada.", 20, "Texto", FontWeights.SemiBold));
                var dica = Texto("Experimenta outra palavra, por exemplo «horários», «site» ou «apresentação». Para voltar, carrega em Esc.", 16, "TextoSuave");
                dica.Margin = new Thickness(0, 8, 0, 0);
                vazio.Children.Add(dica);
                root.Children.Add(vazio);
                return root;
            }
            if (projetos.Count > 0)
            {
                var t = TituloSecao(projetos.Count == 1 ? "1 projeto" : projetos.Count + " projetos");
                t.Margin = new Thickness(0, 0, 0, 16);
                root.Children.Add(t);
                root.Children.Add(GrelhaDeProjetos(projetos));
            }
            if (termos.Count > 0)
            {
                root.Children.Add(TituloSecao(termos.Count == 1 ? "1 palavra no glossário" : termos.Count + " palavras no glossário"));
                root.Children.Add(GrelhaDeTermos(termos));
            }
            return root;
        }
    }
}

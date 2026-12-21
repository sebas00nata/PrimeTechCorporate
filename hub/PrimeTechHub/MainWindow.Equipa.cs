using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
    /// Separador Equipa (calendário, tarefas, avisos) e o "Esta semana" do Início. Só com conta CEO.
    /// Cada mudança vai ao servidor e depois lê-se tudo outra vez, para todos verem o mesmo.
    /// </summary>
    public partial class MainWindow
    {
        private static readonly CultureInfo Pt = new CultureInfo("pt-PT");

        private string _equipaParte = "calendario";
        private DateTime _mesVisto = DateTime.MinValue;
        private DateTime? _diaEscolhido;
        /// <summary>De que lado entra a parte (calendário, tarefas, avisos) que se vai desenhar; 0 = não mudou.</summary>
        private int _sentidoParte;

        private bool PodeMudar => _conta == EstadoConta.ComConta && _equipa != null;

        private EquipaDados Dados => _dadosEquipa ?? (_dadosEquipa = new EquipaDados());

        private static DateTime AgoraUtc => DateTime.UtcNow;

        private static DateTime HojeLisboa => Lisboa.Hoje(DateTime.UtcNow);

        private static string NomeTipo(TipoEvento t) =>
            t == TipoEvento.Reuniao ? "Reunião" : t == TipoEvento.Entrega ? "Entrega" : t == TipoEvento.Apresentacao ? "Apresentação" : "Outro";

        private static SolidColorBrush CorTipo(TipoEvento t)
        {
            var c = t == TipoEvento.Reuniao ? Color.FromRgb(0x38, 0xBD, 0xF8)
                : t == TipoEvento.Entrega ? Color.FromRgb(0xFB, 0xBF, 0x24)
                : t == TipoEvento.Apresentacao ? Color.FromRgb(0x34, 0xD3, 0x99)
                : Color.FromRgb(0x56, 0x65, 0x7F);
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static string Maiuscula(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], Pt) + s.Substring(1);

        /// <summary>"10:00–11:30", "10:00" ou "Dia inteiro".</summary>
        private static string Horas(EquipaEvento e)
        {
            if (e.DiaTodo) return "Dia inteiro";
            var i = Lisboa.DeUtc(e.InicioUtc);
            if (!e.FimUtc.HasValue) return i.ToString("HH:mm");
            var f = Lisboa.DeUtc(e.FimUtc.Value);
            return i.ToString("HH:mm") + "–" + (f.Date == i.Date ? f.ToString("HH:mm") : f.ToString("dd/MM HH:mm"));
        }

        private void IrParaEquipa(string parte)
        {
            _equipaParte = parte;
            if (_separador == "equipa") { _ficha = null; Mostrar(); }
            else IrPara("equipa");
        }

        // ---------- Vista ----------

        private FrameworkElement VistaEquipa()
        {
            if (_mesVisto == DateTime.MinValue) _mesVisto = new DateTime(HojeLisboa.Year, HojeLisboa.Month, 1);
            var root = new StackPanel();
            root.Children.Add(FaixaCeo(CabecalhoVista("Equipa", "A equipa, organizada",
                "Reuniões, entregas e tarefas dos CEOs. O que marcas aqui, os outros veem quando abrirem o Hub.", "users")));

            // Calendário · Tarefas · Avisos, e Atualizar
            var barra = new DockPanel { Margin = new Thickness(0, 0, 0, 22), LastChildFill = false };
            var direita = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (Dados.LidoEmUtc > DateTime.MinValue)
            {
                var quando = Texto("Atualizado às " + Lisboa.DeUtc(Dados.LidoEmUtc).ToString("HH:mm"), 13, "TextoSuave");
                quando.VerticalAlignment = VerticalAlignment.Center;
                quando.Margin = new Thickness(0, 0, 8, 0);
                direita.Children.Add(quando);
            }
            var atualizar = BotaoIconeTexto("refresh", "Atualizar", async () => { if (_conta == EstadoConta.SemInternet) await LigarAsync(); else await LerEquipaAsync(); });
            direita.Children.Add(atualizar);
            DockPanel.SetDock(direita, Dock.Right);
            barra.Children.Add(direita);

            int porAcabar = Dados.Tarefas.Count(t => t.Estado != EstadoTarefa.Feito);
            var partes = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var (id, nome) in new[] { ("calendario", "Calendário"), ("tarefas", "Tarefas" + (porAcabar > 0 ? " · " + porAcabar : "")), ("avisos", "Avisos" + (Dados.Avisos.Count > 0 ? " · " + Dados.Avisos.Count : "")) })
            {
                var p = new ToggleButton { Style = (Style)FindResource("Pastilha"), Tag = "aba", Content = nome, IsChecked = _equipaParte == id, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(18, 9, 18, 9) };
                ComChave(p, "parte-" + id);
                // Checked (e não Click): também funciona com leitores de ecrã, que só alternam o botão.
                p.Checked += (s, e) =>
                {
                    if (_equipaParte == id) return;
                    _sentidoParte = Navegacao.Sentido(new[] { "calendario", "tarefas", "avisos" }, _equipaParte, id);
                    _equipaParte = id;
                    Dispatcher.BeginInvoke(new Action(() => RedesenharMantendoPosicao(paraOTopo: true)));
                };
                p.Unchecked += (s, e) => { if (_equipaParte == id) p.IsChecked = true; };
                partes.Children.Add(p);
            }
            barra.Children.Add(partes);
            root.Children.Add(barra);

            FrameworkElement corpo = _equipaParte == "tarefas" ? VistaTarefas() : _equipaParte == "avisos" ? VistaAvisos() : VistaCalendario();
            root.Children.Add(corpo);
            // Ao mudar de parte, só ela entra, do lado da pastilha escolhida; o resto da página não se mexe.
            if (_sentidoParte != 0)
            {
                Anim.Entrar(corpo, 0, 0, 220, _sentidoParte * 32);
                _entradaAte = DateTime.UtcNow.AddMilliseconds(260);
            }
            _sentidoParte = 0;
            return root;
        }

        /// <summary>O cabeçalho da área CEO numa faixa com o gradiente da marca e a etiqueta "Só contas CEO".</summary>
        private FrameworkElement FaixaCeo(FrameworkElement cabecalho)
        {
            cabecalho.Margin = new Thickness(0);
            var g = new Grid();
            g.Children.Add(cabecalho);
            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            linha.Children.Add(new IconeVetor { Nome = "lock", Tamanho = 16, Foreground = Brushes.White, Margin = new Thickness(0, 0, 8, 0) });
            linha.Children.Add(new TextBlock { Text = "Só contas CEO", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });
            g.Children.Add(new Border
            {
                Background = GradienteMarca(),
                CornerRadius = new CornerRadius(13),
                Padding = new Thickness(12, 5, 14, 5),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Child = linha,
            });
            return new Border
            {
                Background = FaixaMarca(),
                BorderBrush = Res("LinhaForte"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(30, 26, 30, 26),
                Margin = new Thickness(0, 0, 0, 26),
                Child = g,
            };
        }

        private Button BotaoIconeTexto(string glifo, string texto, Func<Task> acao, string estilo = "BotaoTexto")
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new IconeVetor { Nome = glifo, Tamanho = 18, Margin = new Thickness(0, 0, 8, 0) });
            sp.Children.Add(new TextBlock { Text = texto, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button { Style = (Style)FindResource(estilo), Content = sp };
            System.Windows.Automation.AutomationProperties.SetName(b, texto);
            b.Click += async (s, e) =>
            {
                e.Handled = true;
                b.IsEnabled = false;
                try { await acao(); }
                finally { b.IsEnabled = true; }
            };
            return b;
        }

        // ---------- Calendário ----------

        private FrameworkElement VistaCalendario()
        {
            var grid = new Grid { Tag = "blocos" }; // o mês e o dia entram um a seguir ao outro
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bool aoLado = LarguraConteudo >= 900; // num ecrã pequeno, o dia fica por baixo do mês
            if (aoLado)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
            }
            else
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            var esquerda = new StackPanel();
            // ‹ mês › Hoje ......... + Marcar
            var topo = new DockPanel { Margin = new Thickness(0, 0, 0, 14), LastChildFill = false };
            var marcar = BotaoIconeTexto("plus", "Marcar", () => { AbrirEditorEvento(null, _diaEscolhido ?? HojeLisboa); return Task.CompletedTask; }, "BotaoPrincipal");
            marcar.IsEnabled = PodeMudar;
            DockPanel.SetDock(marcar, Dock.Right);
            topo.Children.Add(marcar);
            var nav = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            nav.Children.Add(BotaoSeta("chevron-left", "Mês anterior", () => MudarMes(_mesVisto.AddMonths(-1))));
            var mes = Texto(Maiuscula(_mesVisto.ToString("MMMM 'de' yyyy", Pt)), 22, "Texto", FontWeights.SemiBold, true);
            mes.Foreground = Brushes.White;
            mes.MinWidth = 220;
            mes.TextAlignment = TextAlignment.Center;
            mes.VerticalAlignment = VerticalAlignment.Center;
            nav.Children.Add(mes);
            nav.Children.Add(BotaoSeta("chevron-right", "Mês seguinte", () => MudarMes(_mesVisto.AddMonths(1))));
            var hoje = new Button { Style = (Style)FindResource("BotaoSecundario"), Content = "Hoje", Margin = new Thickness(12, 0, 0, 0), Padding = new Thickness(16, 7, 16, 7) };
            ComChave(hoje, "hoje");
            hoje.Click += (s, e) => { _diaEscolhido = HojeLisboa; MudarMes(HojeLisboa); };
            nav.Children.Add(hoje);
            topo.Children.Add(nav);
            esquerda.Children.Add(topo);

            // Dias da semana
            var semana = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 6) };
            foreach (var d in new[] { "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb", "Dom" })
            {
                var t = Texto(d, 13, "TextoSuave", FontWeights.SemiBold);
                t.Margin = new Thickness(10, 0, 0, 0);
                semana.Children.Add(t);
            }
            esquerda.Children.Add(semana);

            var dias = new UniformGrid { Columns = 7, Rows = 6 };
            foreach (var dia in Calendario.Grelha(_mesVisto.Year, _mesVisto.Month))
                dias.Children.Add(CelulaDia(dia));
            esquerda.Children.Add(new Border { ClipToBounds = true, Child = dias });
            if (_sentidoMes != 0)
            {
                Anim.Entrar(dias, 0, 0, 240, _sentidoMes * 48);
                Anim.Entrar(mes, 0, 0, 240, _sentidoMes * 16);
                _entradaAte = DateTime.UtcNow.AddMilliseconds(280);
                _sentidoMes = 0;
            }

            // Legenda das cores
            var legenda = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            foreach (TipoEvento t in Enum.GetValues(typeof(TipoEvento)))
            {
                var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 18, 0) };
                item.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = CorTipo(t), VerticalAlignment = VerticalAlignment.Center });
                var n = Texto(NomeTipo(t), 13, "TextoSuave");
                n.Margin = new Thickness(6, 0, 0, 0);
                item.Children.Add(n);
                legenda.Children.Add(item);
            }
            esquerda.Children.Add(legenda);
            grid.Children.Add(esquerda);

            var lado = PainelDoDia();
            if (aoLado) Grid.SetColumn(lado, 2);
            else { Grid.SetRow(lado, 1); lado.Margin = new Thickness(0, 28, 0, 0); }
            grid.Children.Add(lado);
            return grid;
        }

        /// <summary>Para que lado entra o mês que se vai desenhar: 1 = seguinte (da direita), -1 = anterior, 0 = é o mesmo.</summary>
        private int _sentidoMes;

        private void MudarMes(DateTime dia)
        {
            var mes = new DateTime(dia.Year, dia.Month, 1);
            _sentidoMes = mes.CompareTo(_mesVisto);
            _mesVisto = mes;
            RedesenharMantendoPosicao();
            _sentidoMes = 0;
        }

        private Button BotaoSeta(string glifo, string nome, Action acao)
        {
            var b = new Button { Style = (Style)FindResource("BotaoTexto"), Content = new IconeVetor { Nome = glifo, Tamanho = 18 }, Padding = new Thickness(12, 9, 12, 9) };
            System.Windows.Automation.AutomationProperties.SetName(b, nome);
            b.Click += (s, e) => { e.Handled = true; acao(); };
            return b;
        }

        private FrameworkElement CelulaDia(DateTime dia)
        {
            bool doMes = dia.Month == _mesVisto.Month;
            bool eHoje = dia == HojeLisboa;
            bool escolhido = _diaEscolhido == dia;
            var eventos = Calendario.DoDia(Dados.Eventos, dia);

            var sp = new StackPanel();
            var numero = new TextBlock
            {
                Text = dia.Day.ToString(),
                FontSize = 13,
                FontWeight = eHoje ? FontWeights.Bold : FontWeights.Normal,
                Foreground = eHoje ? Brushes.White : Res(doMes ? "Texto" : "TextoSuave"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var circulo = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), HorizontalAlignment = HorizontalAlignment.Left,
                Background = eHoje ? Res("Destaque") : Brushes.Transparent, Child = numero, Margin = new Thickness(0, 0, 0, 4),
            };
            if (eHoje) numero.Foreground = Res("Fundo");
            sp.Children.Add(circulo);
            foreach (var ev in eventos.Take(3)) sp.Children.Add(PastilhaEvento(ev));
            if (eventos.Count > 3)
            {
                var mais = Texto("+" + (eventos.Count - 3) + " mais", 12, "TextoSuave");
                mais.Margin = new Thickness(4, 2, 0, 0);
                sp.Children.Add(mais);
            }

            var contorno = new SolidColorBrush(escolhido ? ((SolidColorBrush)Res("Destaque")).Color : ((SolidColorBrush)Res("Linha")).Color);
            var borda = new Border
            {
                Background = Res(escolhido ? "CartaoHover" : doMes ? "Cartao" : "Fundo"),
                BorderBrush = contorno,
                BorderThickness = new Thickness(escolhido ? 2 : 1),
                CornerRadius = new CornerRadius(8),
                Padding = escolhido ? new Thickness(7, 5, 7, 5) : new Thickness(8, 6, 8, 6), // o contorno mais grosso não empurra o que está dentro
                Margin = new Thickness(3),
                MinHeight = 112,
                Child = sp,
                Opacity = doMes ? 1 : 0.55,
            };
            var b = new Button
            {
                Template = (ControlTemplate)FindResource("ModeloSimples"),
                Content = borda,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                FocusVisualStyle = (Style)FindResource("AnelFocoDentro"),
            };
            System.Windows.Automation.AutomationProperties.SetName(b, (eHoje ? "Hoje, " : "") + dia.ToString("d 'de' MMMM", Pt) + (escolhido ? ", escolhido" : "") + (eventos.Count > 0 ? ", " + eventos.Count + (eventos.Count == 1 ? " marcação" : " marcações") : ""));
            ComChave(b, "dia-" + dia.ToString("yyyy-MM-dd"));
            if (!escolhido)
            {
                var normal = contorno.Color;
                var azul = ((SolidColorBrush)Res("LinhaForte")).Color;
                b.MouseEnter += (s, e) => Anim.Cor(contorno, azul);
                b.MouseLeave += (s, e) => Anim.Cor(contorno, normal);
            }
            b.Click += (s, e) =>
            {
                if (e.OriginalSource != b) return;
                // Primeiro clique escolhe o dia; outro clique no dia já escolhido abre "Marcar".
                if (escolhido) { if (PodeMudar) AbrirEditorEvento(null, dia); return; }
                _diaEscolhido = dia;
                MudarMes(dia);
            };
            return b;
        }

        /// <summary>Pastilha pequena de um evento dentro do dia: cor do tipo, hora e título.</summary>
        private FrameworkElement PastilhaEvento(EquipaEvento ev)
        {
            var cor = CorTipo(ev.Tipo);
            var linha = new DockPanel();
            linha.Children.Add(new Border { Width = 3, CornerRadius = new CornerRadius(1.5), Background = cor, Margin = new Thickness(0, 1, 6, 1) });
            var t = new TextBlock
            {
                Text = (ev.DiaTodo ? "" : Lisboa.DeUtc(ev.InicioUtc).ToString("HH:mm") + " ") + ev.Titulo,
                FontSize = 12,
                Foreground = Res("Texto"),
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            linha.Children.Add(t);
            var b = new Button
            {
                Template = (ControlTemplate)FindResource("ModeloSimples"),
                Content = new Border { Background = new SolidColorBrush(Color.FromArgb(0x22, cor.Color.R, cor.Color.G, cor.Color.B)), CornerRadius = new CornerRadius(5), Padding = new Thickness(4, 2, 6, 2), Margin = new Thickness(0, 0, 0, 3), Child = linha },
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                FocusVisualStyle = (Style)FindResource("AnelFocoDentro"),
                ToolTip = Horas(ev) + " · " + ev.Titulo,
            };
            System.Windows.Automation.AutomationProperties.SetName(b, ev.Titulo);
            b.Click += (s, e) => { e.Handled = true; AbrirEditorEvento(ev, null); };
            return b;
        }

        /// <summary>Ao lado do calendário: o dia escolhido, ou os próximos eventos.</summary>
        private FrameworkElement PainelDoDia()
        {
            var sp = new StackPanel();
            if (_diaEscolhido.HasValue)
            {
                var dia = _diaEscolhido.Value;
                var t = Texto(Maiuscula(dia.ToString("dddd, d 'de' MMMM", Pt)), 18, "Texto", FontWeights.SemiBold, true);
                t.Foreground = Brushes.White;
                sp.Children.Add(t);
                var eventos = Calendario.DoDia(Dados.Eventos, dia);
                if (eventos.Count == 0)
                {
                    sp.Children.Add(EstadoVazio("calendar-off", "Nada marcado neste dia."));
                }
                foreach (var ev in eventos) sp.Children.Add(CartaoEvento(ev, false));
                var marcar = BotaoIconeTexto("plus", "Marcar neste dia", () => { AbrirEditorEvento(null, dia); return Task.CompletedTask; }, "BotaoSecundario");
                marcar.Margin = new Thickness(0, 14, 0, 0);
                marcar.HorizontalAlignment = HorizontalAlignment.Left;
                marcar.IsEnabled = PodeMudar;
                sp.Children.Add(marcar);
            }
            else
            {
                var t = Texto("Próximos", 18, "Texto", FontWeights.SemiBold, true);
                t.Foreground = Brushes.White;
                sp.Children.Add(t);
                var prox = Calendario.Proximos(Dados.Eventos, AgoraUtc, 6);
                if (prox.Count == 0)
                {
                    sp.Children.Add(EstadoVazio("calendar-off", "Nada marcado. Carrega num dia para ver ou marcar."));
                }
                foreach (var ev in prox) sp.Children.Add(CartaoEvento(ev, true));
                var dica = Texto("Dica: carrega num dia para o ver; carrega outra vez para marcar.", 13, "TextoSuave");
                dica.Margin = new Thickness(0, 16, 0, 0);
                sp.Children.Add(dica);
            }
            return sp;
        }

        private FrameworkElement CartaoEvento(EquipaEvento ev, bool comDia)
        {
            var sp = new StackPanel();
            var topo = new StackPanel { Orientation = Orientation.Horizontal };
            topo.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = CorTipo(ev.Tipo), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            var quando = (comDia ? Maiuscula(Lisboa.DeUtc(ev.InicioUtc).ToString("ddd, d MMM", Pt)) + " · " : "") + Horas(ev);
            topo.Children.Add(Texto(quando, 13, "TextoSuave"));
            sp.Children.Add(topo);
            var titulo = Texto(ev.Titulo, 16, "Texto", FontWeights.SemiBold);
            titulo.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(titulo);
            if (!string.IsNullOrWhiteSpace(ev.Local)) sp.Children.Add(Texto(ev.Local, 13, "TextoSuave"));
            if (ev.Participantes.Count > 0)
            {
                var quem = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
                foreach (var id in ev.Participantes)
                {
                    var i = Iniciais(Dados.NomeDe(id) ?? "?", 26, 12);
                    ((FrameworkElement)i).Margin = new Thickness(0, 0, 4, 0);
                    quem.Children.Add(i);
                }
                sp.Children.Add(quem);
            }
            var c = CartaoInterativo(sp, () => AbrirEditorEvento(ev, null), ev.Titulo, 16);
            c.Margin = new Thickness(0, 10, 0, 0);
            return c;
        }

        // ---------- Marcar / editar evento ----------

        private void AbrirEditorEvento(EquipaEvento ev, DateTime? dia)
        {
            bool novo = ev == null;
            var inicioL = novo ? (dia ?? HojeLisboa).Date.AddHours(10) : Lisboa.DeUtc(ev.InicioUtc);
            var data = inicioL.Date;
            var hora = ev != null && ev.DiaTodo ? TimeSpan.FromHours(10) : inicioL.TimeOfDay;
            TimeSpan? duracao = novo ? TimeSpan.FromHours(1) : (ev.FimUtc.HasValue && !ev.DiaTodo ? ev.FimUtc.Value - ev.InicioUtc : (TimeSpan?)null);
            var tipo = novo ? TipoEvento.Reuniao : ev.Tipo;
            bool diaTodo = !novo && ev.DiaTodo;
            var quem = new HashSet<Guid>(novo ? (_quem != null ? new[] { _quem.UserId } : new Guid[0]) : ev.Participantes);

            var sp = new StackPanel();
            var titulo = Texto(novo ? "Marcar" : "Editar", 28, "Texto", FontWeights.SemiBold, true);
            titulo.Foreground = Brushes.White;
            sp.Children.Add(titulo);

            sp.Children.Add(Rotulo("O quê", 18));
            var caixaTitulo = new TextBox { Style = (Style)FindResource("CaixaTexto"), Tag = "Ex.: Reunião sobre os slides", MaxLength = 120, Text = ev?.Titulo ?? "", TextWrapping = TextWrapping.NoWrap };
            System.Windows.Automation.AutomationProperties.SetName(caixaTitulo, "Título");
            sp.Children.Add(caixaTitulo);

            sp.Children.Add(Rotulo("Tipo", 16));
            sp.Children.Add(Escolha(Enum.GetValues(typeof(TipoEvento)).Cast<TipoEvento>(), tipo, t => tipo = t, t =>
            {
                var item = new StackPanel { Orientation = Orientation.Horizontal };
                item.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = CorTipo(t), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
                item.Children.Add(new TextBlock { Text = NomeTipo(t) });
                return item;
            }));

            sp.Children.Add(Rotulo("Dia", 8));
            sp.Children.Add(PassoData(() => data, d => data = d, false));

            var diaInteiro = new ToggleButton { Style = (Style)FindResource("Interruptor"), Content = "Dia inteiro", IsChecked = diaTodo, Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(diaInteiro);

            var horasPainel = new StackPanel();
            horasPainel.Children.Add(Rotulo("Hora", 14));
            horasPainel.Children.Add(Passo(() => (DateTime.Today + hora).ToString("HH:mm"),
                () => hora = hora.TotalMinutes <= 7 * 60 ? TimeSpan.FromHours(23.75) : hora - TimeSpan.FromMinutes(15),
                () => hora = hora.TotalMinutes >= 23.75 * 60 ? TimeSpan.FromHours(7) : hora + TimeSpan.FromMinutes(15), "Hora"));
            horasPainel.Children.Add(Rotulo("Quanto tempo", 14));
            var duracoes = new List<TimeSpan?> { null, TimeSpan.FromMinutes(30), TimeSpan.FromHours(1), TimeSpan.FromMinutes(90), TimeSpan.FromHours(2), TimeSpan.FromHours(3) };
            if (duracao.HasValue && !duracoes.Contains(duracao)) duracoes.Add(duracao);
            horasPainel.Children.Add(Escolha(duracoes, duracao, d => duracao = d, d => new TextBlock { Text = NomeDuracao(d) }));
            horasPainel.Visibility = diaTodo ? Visibility.Collapsed : Visibility.Visible;
            sp.Children.Add(horasPainel);
            diaInteiro.Checked += (s, e) => { diaTodo = true; horasPainel.Visibility = Visibility.Collapsed; };
            diaInteiro.Unchecked += (s, e) => { diaTodo = false; horasPainel.Visibility = Visibility.Visible; };

            sp.Children.Add(Rotulo("Onde (opcional)", 8));
            var caixaLocal = new TextBox { Style = (Style)FindResource("CaixaTexto"), Tag = "Ex.: Sala 12, Discord", MaxLength = 120, Text = ev?.Local ?? "", TextWrapping = TextWrapping.NoWrap };
            sp.Children.Add(caixaLocal);

            if (Dados.Membros.Count > 0)
            {
                sp.Children.Add(Rotulo("Quem vai", 16));
                sp.Children.Add(EscolhaVarios(Dados.Membros, quem));
            }

            sp.Children.Add(Rotulo("Notas (opcional)", 8));
            var caixaNotas = NotasCaixa(ev?.Notas);
            sp.Children.Add(caixaNotas);

            var erro = new LinhaErro(Res("Erro"));
            erro.Margin = new Thickness(0, 14, 0, 0);
            sp.Children.Add(erro);

            var guardar = new Button { Style = (Style)FindResource("BotaoPrincipal"), Content = novo ? "Marcar" : "Guardar" };
            var cancelar = new Button { Style = (Style)FindResource("BotaoSecundario"), Content = "Cancelar" };
            var botoes = Botoes(guardar, cancelar);
            Button apagar = null;
            if (!novo)
            {
                apagar = BotaoApagar(erro, () => _equipa.ApagarEventoAsync(ev.Id));
                botoes.Children.Add(apagar);
            }
            sp.Children.Add(botoes);
            if (!PodeMudar) SoParaVer(sp, guardar, apagar);

            guardar.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(caixaTitulo.Text)) { MostrarErro(erro, "Escreve o que é (por exemplo, \"Reunião dos slides\").", caixaTitulo); caixaTitulo.Focus(); return; }
                var e2 = new EquipaEvento
                {
                    Id = ev?.Id ?? 0,
                    Titulo = caixaTitulo.Text.Trim(),
                    Tipo = tipo,
                    DiaTodo = diaTodo,
                    Local = caixaLocal.Text,
                    Notas = caixaNotas.Text,
                    Participantes = quem.ToList(),
                };
                e2.InicioUtc = Lisboa.ParaUtc(diaTodo ? data : data + hora);
                e2.FimUtc = !diaTodo && duracao.HasValue ? e2.InicioUtc + duracao.Value
                    : diaTodo ? Calendario.FimDiaTodo(ev, e2.InicioUtc) // vários dias (ex.: férias): mantém quantos eram
                    : (DateTime?)null;
                guardar.IsEnabled = false;
                if (await MudarAsync(() => _equipa.GuardarEventoAsync(e2), erro))
                {
                    _diaEscolhido = data;
                    _mesVisto = new DateTime(data.Year, data.Month, 1);
                    FecharPainel();
                    RedesenharMantendoPosicao();
                }
                guardar.IsEnabled = true;
            };
            cancelar.Click += (s, e) => { if (!_aGuardar) FecharPainel(); };

            AbrirPainel(sp, 600);
            if (novo && IsActive) caixaTitulo.Focus();
        }

        private static string NomeDuracao(TimeSpan? d)
        {
            if (!d.HasValue) return "Sem fim";
            var t = d.Value;
            if (t.TotalMinutes < 60) return (int)t.TotalMinutes + " min";
            return (int)t.TotalHours + " h" + (t.Minutes > 0 ? " " + t.Minutes : "");
        }

        private TextBox NotasCaixa(string texto)
        {
            var t = new TextBox
            {
                Style = (Style)FindResource("CaixaTexto"),
                Tag = "O que é preciso levar, preparar…",
                MaxLength = 1000,
                AcceptsReturn = true,
                MinHeight = 84,
                VerticalContentAlignment = VerticalAlignment.Top,
                Text = texto ?? "",
            };
            System.Windows.Automation.AutomationProperties.SetName(t, "Notas");
            return t;
        }

        /// <summary>Botão "Apagar" que pede uma segunda confirmação no próprio botão.</summary>
        private Button BotaoApagar(LinhaErro erro, Func<Task> apagar)
        {
            var b = new Button { Style = (Style)FindResource("BotaoTexto"), Content = "Apagar", Foreground = Res("Erro") };
            bool confirmar = false;
            b.Click += async (s, e) =>
            {
                if (!confirmar)
                {
                    confirmar = true;
                    b.Content = "Apagar mesmo? Carrega outra vez";
                    return;
                }
                b.IsEnabled = false;
                if (await MudarAsync(apagar, erro)) FecharPainel();
                b.IsEnabled = true;
            };
            return b;
        }

        /// <summary>Sem internet: o painel abre só para ver.</summary>
        private void SoParaVer(StackPanel sp, Button guardar, Button apagar)
        {
            guardar.IsEnabled = false;
            if (apagar != null) apagar.IsEnabled = false;
            var nota = Texto("Sem internet: só para ver. Para mudar, liga a internet.", 14, "TextoSuave");
            nota.Margin = new Thickness(0, 14, 0, 0);
            sp.Children.Insert(sp.Children.Count - 1, nota);
        }

        /// <summary>Manda a mudança ao servidor e lê tudo de novo. Mostra os erros no painel.</summary>
        private async Task<bool> MudarAsync(Func<Task> acao, LinhaErro erro)
        {
            if (!PodeMudar)
            {
                var porque = _conta == EstadoConta.SemConta ? "A sessão terminou. Entra outra vez para mudar." : "Sem internet. Para mudar, liga a internet.";
                if (erro != null) MostrarErro(erro, porque); else Mensagem(porque, TipoNota.Aviso);
                return false;
            }
            // Enquanto o pedido está a meio, o painel não se fecha (senão o resultado ou o erro perdiam-se).
            _aGuardar = true;
            try
            {
                await acao();
                await LerEquipaAsync();
                return true;
            }
            catch (SupabaseErro e)
            {
                switch (e.Tipo)
                {
                    case ErroTipo.JaApagado:
                        FecharPainel();
                        Mensagem(e.Message, TipoNota.Aviso);
                        await LerEquipaAsync();
                        break;
                    case ErroTipo.SessaoRecusada:
                    case ErroTipo.SemPermissao:
                        FecharPainel();
                        TratarErroConta(e);
                        break;
                    default:
                        if (erro != null) MostrarErro(erro, e.Message); else Mensagem(e.Message, TipoNota.Aviso);
                        break;
                }
                return false;
            }
            finally { _aGuardar = false; }
        }

        // ---------- Escolhas (pastilhas) e passos (‹ valor ›) ----------

        private WrapPanel Escolha<T>(IEnumerable<T> opcoes, T atual, Action<T> mudou, Func<T, object> conteudo)
        {
            var wp = new WrapPanel();
            var botoes = new List<(ToggleButton B, T V)>();
            foreach (var o in opcoes)
            {
                var b = new ToggleButton { Style = (Style)FindResource("Pastilha"), Content = conteudo(o), IsChecked = Equals(o, atual) };
                var valor = o;
                // Uma escolha sempre: marcar uma desmarca as outras; desmarcar a atual não deixa ficar sem nenhuma.
                b.Checked += (s, e) =>
                {
                    atual = valor;
                    foreach (var (bb, _) in botoes) if (!ReferenceEquals(bb, b)) bb.IsChecked = false;
                    mudou(valor);
                };
                b.Unchecked += (s, e) => { if (Equals(atual, valor)) b.IsChecked = true; };
                botoes.Add((b, o));
                wp.Children.Add(b);
            }
            return wp;
        }

        private WrapPanel EscolhaVarios(IEnumerable<Membro> membros, HashSet<Guid> escolhidos)
        {
            var wp = new WrapPanel();
            foreach (var m in membros)
            {
                var item = new StackPanel { Orientation = Orientation.Horizontal };
                item.Children.Add(Iniciais(m.Nome, 24, 12));
                item.Children.Add(new TextBlock { Text = m.Nome, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
                var b = new ToggleButton { Style = (Style)FindResource("Pastilha"), Content = item, IsChecked = escolhidos.Contains(m.Id), Padding = new Thickness(8, 6, 14, 6) };
                var id = m.Id;
                b.Checked += (s, e) => escolhidos.Add(id);
                b.Unchecked += (s, e) => escolhidos.Remove(id);
                wp.Children.Add(b);
            }
            return wp;
        }

        /// <summary>‹ valor › — o valor muda com as setas.</summary>
        private FrameworkElement Passo(Func<string> texto, Action menos, Action mais, string nome)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            var valor = Texto(texto(), 16, "Texto", FontWeights.SemiBold);
            valor.MinWidth = 90;
            valor.TextAlignment = TextAlignment.Center;
            valor.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(BotaoSeta("chevron-left", "Menos (" + nome + ")", () => { menos(); valor.Text = texto(); }));
            sp.Children.Add(valor);
            sp.Children.Add(BotaoSeta("chevron-right", "Mais (" + nome + ")", () => { mais(); valor.Text = texto(); }));
            return sp;
        }

        /// <summary>Data com ‹ › e atalhos "Hoje", "Amanhã", "+1 semana".</summary>
        private FrameworkElement PassoData(Func<DateTime> obter, Action<DateTime> definir, bool comSemana)
        {
            var wp = new WrapPanel();
            var valor = Texto("", 16, "Texto", FontWeights.SemiBold);
            valor.MinWidth = 250;
            valor.TextAlignment = TextAlignment.Center;
            valor.VerticalAlignment = VerticalAlignment.Center;
            void Mostrar() => valor.Text = Maiuscula(obter().ToString("ddd, d 'de' MMMM 'de' yyyy", Pt));
            Mostrar();
            wp.Children.Add(BotaoSeta("chevron-left", "Dia anterior", () => { definir(obter().AddDays(-1)); Mostrar(); }));
            wp.Children.Add(valor);
            wp.Children.Add(BotaoSeta("chevron-right", "Dia seguinte", () => { definir(obter().AddDays(1)); Mostrar(); }));
            var atalhos = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            foreach (var (rotulo, dias) in comSemana ? new[] { ("Hoje", 0), ("+1 semana", 7) } : new[] { ("Hoje", 0), ("Amanhã", 1) })
            {
                var b = new Button { Style = (Style)FindResource("BotaoTexto"), Content = rotulo, Padding = new Thickness(10, 6, 10, 6) };
                var n = dias;
                b.Click += (s, e) => { definir(HojeLisboa.AddDays(n)); Mostrar(); };
                atalhos.Children.Add(b);
            }
            wp.Children.Add(atalhos);
            return wp;
        }

        // ---------- Tarefas ----------

        private static readonly (EstadoTarefa Estado, string Nome)[] Colunas3 =
        {
            (EstadoTarefa.PorFazer, "Por fazer"), (EstadoTarefa.EmCurso, "Em curso"), (EstadoTarefa.Feito, "Feito"),
        };

        private readonly Dictionary<long, FrameworkElement> _cartoesTarefa = new Dictionary<long, FrameworkElement>();

        /// <summary>Onde está cada cartão do quadro, se ele estiver à vista.</summary>
        private Dictionary<long, Point> LugaresDasTarefas() => _cartoesTarefa
            .Where(c => c.Value.IsArrangeValid && c.Value.ActualWidth > 0 && Vista.IsAncestorOf(c.Value))
            .ToDictionary(c => c.Key, c => c.Value.TransformToAncestor(Vista).Transform(new Point(0, 0)));

        /// <summary>Leva cada cartão, a deslizar, de onde estava até onde ficou: vê-se a tarefa mudar de coluna.</summary>
        private void LevarTarefas(Dictionary<long, Point> antes)
        {
            if (!Anim.Ligadas || antes.Count == 0 || _cartoesTarefa.Count == 0 || !Vista.IsAncestorOf(_cartoesTarefa.Values.First())) return;
            Vista.UpdateLayout();
            foreach (var c in _cartoesTarefa)
            {
                if (!antes.TryGetValue(c.Key, out var de)) continue;
                var d = de - c.Value.TransformToAncestor(Vista).Transform(new Point(0, 0));
                if (d.Length < 1) continue;
                // A coluna de chegada fica por cima das outras enquanto o cartão as atravessa.
                if (Math.Abs(d.X) > 1 && c.Value.Parent is FrameworkElement col && col.Parent is Border coluna) Panel.SetZIndex(coluna, 1);
                Anim.Viajar(c.Value, d.X, d.Y, 360);
                _entradaAte = DateTime.UtcNow.AddMilliseconds(400);
            }
        }

        private FrameworkElement VistaTarefas()
        {
            _cartoesTarefa.Clear();
            var root = new StackPanel();
            var plano = _cronograma.Plano(Dados);
            // Só com a equipa já lida (logo depois de entrar ainda está vazia) e enquanto nada do cronograma foi trazido.
            if (plano.Total > 0 && _conta != EstadoConta.SemConta && Dados.LidoEmUtc > DateTime.MinValue && !_cronograma.JaImportado(Dados))
                root.Children.Add(FaixaCronograma(plano));
            var g = new UniformGrid { Columns = 3, Margin = new Thickness(-8, 0, -8, 0) };
            root.Children.Add(g);
            foreach (var (estado, nome) in Colunas3)
            {
                var tarefas = Dados.Tarefas.Where(t => t.Estado == estado).ToList();
                var col = new StackPanel();
                var topo = new DockPanel { Margin = new Thickness(4, 0, 4, 10), LastChildFill = false, MinHeight = 40 }; // a mesma altura com e sem botão
                if (estado == EstadoTarefa.PorFazer)
                {
                    var nova = BotaoIconeTexto("plus", "Nova tarefa", () => { AbrirEditorTarefa(null); return Task.CompletedTask; });
                    nova.IsEnabled = PodeMudar;
                    DockPanel.SetDock(nova, Dock.Right);
                    topo.Children.Add(nova);
                }
                var t = Texto(nome + "  " + tarefas.Count, 16, "Texto", FontWeights.SemiBold, true);
                t.Foreground = Brushes.White;
                t.VerticalAlignment = VerticalAlignment.Center;
                topo.Children.Add(t);
                col.Children.Add(topo);
                if (tarefas.Count == 0)
                {
                    col.Children.Add(estado == EstadoTarefa.Feito ? EstadoVazio("circle-check", "As tarefas acabadas ficam aqui.")
                        : estado == EstadoTarefa.EmCurso ? EstadoVazio("clock", "Nada em curso. Usa a seta de uma tarefa para a começar.")
                        : EstadoVazio("checklist", "Nada por fazer. Cria uma em «Nova tarefa»."));
                }
                foreach (var tarefa in tarefas)
                {
                    var cartao = CartaoTarefa(tarefa);
                    _cartoesTarefa[tarefa.Id] = cartao;
                    col.Children.Add(cartao);
                }

                g.Children.Add(new Border
                {
                    Background = Res("FundoAlto"),
                    BorderBrush = Res("Linha"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(12),
                    Margin = new Thickness(8),
                    MinHeight = 320,
                    Child = col,
                });
            }
            return root;
        }

        // ---------- Cronograma da PAP ----------

        /// <summary>Faixa por cima do quadro: o que do cronograma ainda não está na Equipa, com o botão para o trazer.</summary>
        private FrameworkElement FaixaCronograma(ImportPlano plano)
        {
            var caixa = new Border
            {
                Background = FaixaMarca(),
                BorderBrush = Res("LinhaForte"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(22, 18, 22, 18),
                Margin = new Thickness(0, 0, 0, 18),
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var q = QuadradoIcone("calendar", 46, 24);
            q.Margin = new Thickness(0, 0, 18, 0);
            g.Children.Add(q);

            var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var t = Texto("O cronograma da PAP ainda não está no quadro", 16, "Texto", FontWeights.SemiBold, true);
            t.Foreground = Brushes.White;
            textos.Children.Add(t);
            textos.Children.Add(Texto(ResumoPlano(plano) + " de janeiro a abril de 2027, com quem faz o quê e os prazos.", 14, "TextoSuave"));
            Grid.SetColumn(textos, 1);
            g.Children.Add(textos);

            var trazer = BotaoIconeTexto("download", "Trazer o cronograma", () => { AbrirImportarCronograma(); return Task.CompletedTask; }, "BotaoPrincipal");
            trazer.IsEnabled = PodeMudar;
            trazer.ToolTip = PodeMudar ? "Cria as tarefas e as marcações que faltam" : "Liga a internet para trazer o cronograma";
            trazer.VerticalAlignment = VerticalAlignment.Center;
            trazer.Margin = new Thickness(18, 0, 0, 0);
            Grid.SetColumn(trazer, 2);
            g.Children.Add(trazer);
            caixa.Child = g;
            return caixa;
        }

        private static string ResumoPlano(ImportPlano p)
        {
            var partes = new List<string>();
            if (p.Tarefas.Count > 0) partes.Add(p.Tarefas.Count + (p.Tarefas.Count == 1 ? " tarefa" : " tarefas"));
            if (p.Eventos.Count > 0) partes.Add(p.Eventos.Count + (p.Eventos.Count == 1 ? " marcação" : " marcações"));
            return Maiuscula(string.Join(" e ", partes));
        }

        private void AbrirImportarCronograma()
        {
            var plano = _cronograma.Plano(Dados);
            if (plano.Total == 0) return;

            var sp = new StackPanel();
            var titulo = Texto("Trazer o cronograma da PAP?", 22, "Texto", FontWeights.SemiBold, true);
            titulo.Foreground = Brushes.White;
            sp.Children.Add(titulo);
            var frase = Texto("Vai criar " + ResumoPlano(plano).ToLower(Pt) + ", com a tua conta. Cada tarefa fica com o prazo do cronograma " +
                              "e com quem a faz, quando essa pessoa tem conta CEO; os nomes ficam sempre nas notas. " +
                              "O que já está no quadro não se repete.", 14, "TextoSuave");
            frase.Margin = new Thickness(0, 10, 0, 0);
            frase.LineHeight = 23;
            sp.Children.Add(frase);

            // As primeiras tarefas, para se ver o que vem.
            var lista = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
            foreach (var tf in plano.Tarefas.Take(5))
                lista.Children.Add(Texto("•  " + tf.Titulo + " · até " + tf.Prazo.Value.ToString("d 'de' MMM", Pt), 14, "Texto"));
            int resto = plano.Tarefas.Count - 5 + plano.Eventos.Count;
            if (resto > 0) lista.Children.Add(Texto("…e mais " + resto + ".", 14, "TextoSuave"));
            sp.Children.Add(lista);

            var progresso = Texto("", 14, "Destaque");
            progresso.Margin = new Thickness(0, 14, 0, 0);
            progresso.Visibility = Visibility.Collapsed;
            sp.Children.Add(progresso);
            var erro = new LinhaErro(Res("Erro"));
            erro.Margin = new Thickness(0, 10, 0, 0);
            sp.Children.Add(erro);

            var trazer = new Button { Style = (Style)FindResource("BotaoPrincipal"), Content = "Trazer", IsDefault = true };
            var cancelar = new Button { Style = (Style)FindResource("BotaoSecundario"), Content = "Cancelar" };
            sp.Children.Add(Botoes(trazer, cancelar));

            trazer.Click += async (s, e) =>
            {
                trazer.IsEnabled = cancelar.IsEnabled = false;
                erro.Visibility = Visibility.Collapsed;
                progresso.Text = "A ver o que já está no quadro…";
                progresso.Visibility = Visibility.Visible;
                int feitos = 0, total = 0;
                var api = _equipa;
                bool ok = false;
                try
                {
                    ok = await MudarAsync(async () =>
                    {
                        // Relê a equipa antes de criar: o que se via podia estar desatualizado (acabou de se entrar,
                        // ou outro CEO já trouxe o cronograma noutro PC). Assim nunca se cria o que já lá está.
                        plano = _cronograma.Plano(await api.LerTudoAsync());
                        total = plano.Total;
                        // Uma coisa de cada vez; cada coisa criada sai do plano: "Tentar outra vez" cria só o que falta.
                        foreach (var tf in plano.Tarefas.ToList())
                        {
                            progresso.Text = "A criar " + (feitos + 1) + " de " + total + "…";
                            await api.GuardarTarefaAsync(tf);
                            plano.Tarefas.Remove(tf);
                            feitos++;
                        }
                        foreach (var ev in plano.Eventos.ToList())
                        {
                            progresso.Text = "A criar " + (feitos + 1) + " de " + total + "…";
                            await api.GuardarEventoAsync(ev);
                            plano.Eventos.Remove(ev);
                            feitos++;
                        }
                        progresso.Text = "A atualizar o quadro…";
                    }, erro);
                }
                catch (Exception ex) when (!(ex is SupabaseErro))
                {
                    // Resposta inesperada do servidor: não deixa o painel preso nem esconde o que já foi criado.
                    MostrarErro(erro, "Algo correu mal (" + ex.Message + ").");
                    await LerEquipaAsync();
                }
                if (ok)
                {
                    FecharPainel();
                    if (total == 0) Mensagem("O cronograma já estava no quadro: não foi preciso criar nada.");
                    RedesenharMantendoPosicao();
                    return;
                }
                if (feitos > 0)
                {
                    erro.Text = "Ficaram criadas " + feitos + " de " + total + ". " + erro.Text + " Carrega em «Tentar outra vez» para criar só o que falta.";
                    erro.Visibility = Visibility.Visible;
                    await LerEquipaAsync();
                }
                progresso.Visibility = Visibility.Collapsed;
                trazer.IsEnabled = cancelar.IsEnabled = true;
                trazer.Content = "Tentar outra vez";
            };
            cancelar.Click += (s, e) => { if (!_aGuardar) FecharPainel(); };
            AbrirPainel(sp, 560, fechaFora: true);
        }

        private FrameworkElement CartaoTarefa(EquipaTarefa t)
        {
            var sp = new StackPanel();
            var titulo = Texto(t.Titulo, 14, "Texto", FontWeights.SemiBold);
            if (t.Estado == EstadoTarefa.Feito) titulo.Foreground = Res("TextoSuave");
            sp.Children.Add(titulo);

            var baixo = new DockPanel { Margin = new Thickness(0, 10, 0, 0), LastChildFill = false };
            // ◀ ▶ para mudar de coluna
            var setas = new StackPanel { Orientation = Orientation.Horizontal };
            if (t.Estado != EstadoTarefa.PorFazer) setas.Children.Add(BotaoMover(t, -1));
            if (t.Estado != EstadoTarefa.Feito) setas.Children.Add(BotaoMover(t, +1));
            DockPanel.SetDock(setas, Dock.Right);
            baixo.Children.Add(setas);

            var info = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (t.Responsavel.HasValue)
            {
                var i = Iniciais(Dados.NomeDe(t.Responsavel) ?? "?", 26, 12);
                info.Children.Add(i);
            }
            if (t.Prazo.HasValue)
            {
                bool atrasada = Calendario.Atrasada(t, AgoraUtc);
                bool hoje = t.Prazo.Value.Date == HojeLisboa && t.Estado != EstadoTarefa.Feito;
                var p = atrasada ? EtiquetaAtrasada(t) : Texto((hoje ? "Hoje · " : "Até ") + t.Prazo.Value.ToString("d MMM", Pt), 13, hoje ? "Amarelo" : "TextoSuave");
                p.Margin = new Thickness(t.Responsavel.HasValue ? 8 : 0, 0, 0, 0);
                p.VerticalAlignment = VerticalAlignment.Center;
                info.Children.Add(p);
            }
            baixo.Children.Add(info);
            sp.Children.Add(baixo);

            var c = ComChave(CartaoInterativo(sp, () => AbrirEditorTarefa(t), t.Titulo, 14), "tarefa-" + t.Id);
            c.Margin = new Thickness(0, 0, 0, 10);
            return c;
        }

        /// <summary>O prazo de uma tarefa atrasada: com ícone e palavra, para não depender só da cor.</summary>
        private FrameworkElement EtiquetaAtrasada(EquipaTarefa t)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new IconeVetor { Nome = "alert-circle", Tamanho = 14, Foreground = Res("AtrasadaTexto"), Margin = new Thickness(0, 0, 5, 0) });
            sp.Children.Add(Texto("Atrasada · " + t.Prazo.Value.ToString("d MMM", Pt), 13, "AtrasadaTexto"));
            return new Border { Background = Res("AtrasadaFundo"), CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 2, 9, 3), Child = sp };
        }

        /// <summary>Uma lista sem nada: diz o que ali aparece e, se der, o que fazer.</summary>
        private FrameworkElement EstadoVazio(string icone, string texto)
        {
            var dp = new DockPanel { Margin = new Thickness(2, 12, 0, 8) };
            var i = new IconeVetor { Nome = icone, Foreground = Res("Cinza"), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Top };
            DockPanel.SetDock(i, Dock.Left);
            dp.Children.Add(i);
            dp.Children.Add(Texto(texto, 14, "TextoSuave"));
            return dp;
        }

        private Button BotaoMover(EquipaTarefa t, int passo)
        {
            var destino = (EstadoTarefa)((int)t.Estado + passo);
            Button b = null;
            b = BotaoSeta(passo < 0 ? "chevron-left" : "chevron-right", "Passar «" + t.Titulo + "» para " + Colunas3[(int)destino].Nome, async () =>
            {
                LembrarFoco(b);
                b.IsEnabled = false; // um duplo clique não manda o pedido duas vezes
                var copia = new EquipaTarefa { Id = t.Id, Titulo = t.Titulo, Estado = destino, Responsavel = t.Responsavel, Prazo = t.Prazo, Notas = t.Notas };
                // (Se correr bem, a leitura que vem a seguir já redesenha o quadro e leva o cartão.)
                if (!await MudarAsync(() => _equipa.GuardarTarefaAsync(copia), null)) b.IsEnabled = PodeMudar;
            });
            ComChave(b, "tarefa-" + t.Id + "/mover" + passo);
            b.Padding = new Thickness(9, 6, 9, 6);
            b.ToolTip = "Passar para \"" + Colunas3[(int)destino].Nome + "\"";
            b.IsEnabled = PodeMudar;
            return b;
        }

        private void AbrirEditorTarefa(EquipaTarefa t)
        {
            bool nova = t == null;
            var estado = t?.Estado ?? EstadoTarefa.PorFazer;
            Guid? responsavel = nova ? _quem?.UserId : t.Responsavel;
            bool temPrazo = !nova && t.Prazo.HasValue;
            var prazo = t?.Prazo ?? HojeLisboa.AddDays(7);

            var sp = new StackPanel();
            var titulo = Texto(nova ? "Nova tarefa" : "Editar tarefa", 28, "Texto", FontWeights.SemiBold, true);
            titulo.Foreground = Brushes.White;
            sp.Children.Add(titulo);

            sp.Children.Add(Rotulo("O que é preciso fazer", 18));
            var caixaTitulo = new TextBox { Style = (Style)FindResource("CaixaTexto"), Tag = "Ex.: Acabar o estudo económico", MaxLength = 120, Text = t?.Titulo ?? "", TextWrapping = TextWrapping.NoWrap };
            System.Windows.Automation.AutomationProperties.SetName(caixaTitulo, "Título");
            sp.Children.Add(caixaTitulo);

            if (Dados.Membros.Count > 0)
            {
                sp.Children.Add(Rotulo("Quem faz", 16));
                var opcoes = new List<Guid?> { null };
                opcoes.AddRange(Dados.Membros.Select(m => (Guid?)m.Id));
                sp.Children.Add(Escolha(opcoes, responsavel, r => responsavel = r, r =>
                {
                    if (!r.HasValue) return new TextBlock { Text = "Ninguém" };
                    var item = new StackPanel { Orientation = Orientation.Horizontal };
                    var nome = Dados.NomeDe(r);
                    item.Children.Add(Iniciais(nome, 24, 12));
                    item.Children.Add(new TextBlock { Text = nome, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
                    return item;
                }));
            }

            sp.Children.Add(Rotulo("Prazo", 8));
            var comPrazo = new ToggleButton { Style = (Style)FindResource("Interruptor"), Content = "Tem prazo", IsChecked = temPrazo, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(comPrazo);
            var data = PassoData(() => prazo, d => prazo = d, true);
            ((FrameworkElement)data).Margin = new Thickness(0, 10, 0, 0);
            data.Visibility = temPrazo ? Visibility.Visible : Visibility.Collapsed;
            sp.Children.Add(data);
            comPrazo.Checked += (s, e) => { temPrazo = true; data.Visibility = Visibility.Visible; };
            comPrazo.Unchecked += (s, e) => { temPrazo = false; data.Visibility = Visibility.Collapsed; };

            sp.Children.Add(Rotulo("Em que ponto está", 16));
            sp.Children.Add(Escolha(Colunas3.Select(c => c.Estado), estado, e => estado = e, e => new TextBlock { Text = Colunas3[(int)e].Nome }));

            sp.Children.Add(Rotulo("Notas (opcional)", 8));
            var caixaNotas = NotasCaixa(t?.Notas);
            sp.Children.Add(caixaNotas);

            var erro = new LinhaErro(Res("Erro"));
            erro.Margin = new Thickness(0, 14, 0, 0);
            sp.Children.Add(erro);

            var guardar = new Button { Style = (Style)FindResource("BotaoPrincipal"), Content = nova ? "Criar tarefa" : "Guardar" };
            var cancelar = new Button { Style = (Style)FindResource("BotaoSecundario"), Content = "Cancelar" };
            var botoes = Botoes(guardar, cancelar);
            Button apagar = null;
            if (!nova)
            {
                apagar = BotaoApagar(erro, () => _equipa.ApagarTarefaAsync(t.Id));
                botoes.Children.Add(apagar);
            }
            sp.Children.Add(botoes);
            if (!PodeMudar) SoParaVer(sp, guardar, apagar);

            guardar.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(caixaTitulo.Text)) { MostrarErro(erro, "Escreve o que é preciso fazer.", caixaTitulo); caixaTitulo.Focus(); return; }
                var t2 = new EquipaTarefa
                {
                    Id = t?.Id ?? 0,
                    Titulo = caixaTitulo.Text.Trim(),
                    Estado = estado,
                    Responsavel = responsavel,
                    Prazo = temPrazo ? prazo.Date : (DateTime?)null,
                    Notas = caixaNotas.Text,
                };
                guardar.IsEnabled = false;
                if (await MudarAsync(() => _equipa.GuardarTarefaAsync(t2), erro)) FecharPainel();
                guardar.IsEnabled = true;
            };
            cancelar.Click += (s, e) => { if (!_aGuardar) FecharPainel(); };

            AbrirPainel(sp, 600);
            if (nova && IsActive) caixaTitulo.Focus();
        }

        // ---------- Avisos ----------

        private FrameworkElement VistaAvisos()
        {
            var root = new StackPanel();
            // Até 820 de largura (linhas curtas leem-se melhor), encostado à esquerda.
            var largura = new Grid();
            largura.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 820 });
            largura.Children.Add(root);

            var escrever = new StackPanel();
            var caixa = new TextBox { Style = (Style)FindResource("CaixaTexto"), Tag = "Escrever um aviso para a equipa…", MaxLength = 280, IsEnabled = PodeMudar };
            System.Windows.Automation.AutomationProperties.SetName(caixa, "Escrever um aviso");
            escrever.Children.Add(caixa);
            var linha = new DockPanel { Margin = new Thickness(0, 10, 0, 0), LastChildFill = false };
            var publicar = new Button { Style = (Style)FindResource("BotaoPrincipal"), Content = "Publicar", IsEnabled = false };
            DockPanel.SetDock(publicar, Dock.Right);
            linha.Children.Add(publicar);
            var conta = Texto("0 / 280", 13, "TextoSuave");
            conta.VerticalAlignment = VerticalAlignment.Center;
            linha.Children.Add(conta);
            escrever.Children.Add(linha);
            caixa.TextChanged += (s, e) =>
            {
                conta.Text = caixa.Text.Length + " / 280";
                publicar.IsEnabled = PodeMudar && caixa.Text.Trim().Length > 0;
            };
            async Task Publicar()
            {
                var texto = caixa.Text.Trim();
                if (texto.Length == 0) return;
                LembrarFoco(caixa);
                publicar.IsEnabled = caixa.IsEnabled = false;
                if (!await MudarAsync(() => _equipa.PublicarAvisoAsync(texto), null)) publicar.IsEnabled = caixa.IsEnabled = true;
            }
            publicar.Click += async (s, e) => await Publicar();
            caixa.KeyDown += async (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; await Publicar(); } };
            root.Children.Add(new Border
            {
                Background = Res("Cartao"), BorderBrush = Res("Linha"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12), Padding = new Thickness(18), Child = escrever,
            });

            if (Dados.Avisos.Count == 0)
            {
                root.Children.Add(EstadoVazio("message-circle", "Ainda não há avisos. Escreve o primeiro: por exemplo, «A reunião de quinta passou para as 15h»."));
            }
            foreach (var a in Dados.Avisos) root.Children.Add(CartaoAviso(a));
            return largura;
        }

        private FrameworkElement CartaoAviso(EquipaAviso a)
        {
            var nome = Dados.NomeDe(a.CriadoPor) ?? "Alguém";
            var dp = new DockPanel { LastChildFill = true };
            var apagar = BotaoSeta("trash", "Apagar o aviso de " + nome + ": " + a.Texto, () => Confirmar("Apagar o aviso «" + (a.Texto.Length > 90 ? a.Texto.Substring(0, 90).TrimEnd() + "…" : a.Texto) + "»?", "Apagar", () => MudarAsync(() => _equipa.ApagarAvisoAsync(a.Id), null)));
            ComChave(apagar, "aviso-" + a.Id);
            apagar.ToolTip = "Apagar aviso";
            apagar.IsEnabled = PodeMudar;
            apagar.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(apagar, Dock.Right);
            dp.Children.Add(apagar);
            var i = Iniciais(nome, 36, 14);
            ((FrameworkElement)i).VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(i, Dock.Left);
            dp.Children.Add(i);
            var textos = new StackPanel { Margin = new Thickness(14, 0, 8, 0) };
            var cab = new StackPanel { Orientation = Orientation.Horizontal };
            cab.Children.Add(Texto(nome, 14, "Texto", FontWeights.SemiBold));
            var quando = Texto("  ·  " + Calendario.Ha(a.CriadoEmUtc, AgoraUtc), 13, "TextoSuave");
            quando.ToolTip = Lisboa.DeUtc(a.CriadoEmUtc).ToString("dd/MM/yyyy HH:mm");
            cab.Children.Add(quando);
            textos.Children.Add(cab);
            var t = Texto(a.Texto, 14, "Texto");
            t.Margin = new Thickness(0, 4, 0, 0);
            textos.Children.Add(t);
            dp.Children.Add(textos);
            return new Border
            {
                Background = Res("Cartao"), BorderBrush = Res("Linha"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 14, 10, 14), Margin = new Thickness(0, 12, 0, 0), Child = dp,
            };
        }

        // ---------- "Esta semana" no Início ----------

        private FrameworkElement BlocoEstaSemana()
        {
            var root = new StackPanel();
            root.Children.Add(TituloSecao("Esta semana", _conta == EstadoConta.SemInternet ? "Sem internet: o que estava guardado" : null));
            var g = Grelha(Colunas(330) >= 3 ? 3 : 1);

            // Contagem para a apresentação
            var dias = Calendario.DiasParaApresentacao(Dados.Eventos, AgoraUtc);
            var c1 = new StackPanel();
            if (dias.HasValue)
            {
                var n = Texto(dias.Value == 0 ? "É hoje!" : dias.Value.ToString(), dias.Value == 0 ? 28 : 40, "Verde", FontWeights.SemiBold, true);
                c1.Children.Add(n);
                c1.Children.Add(Texto(dias.Value == 0 ? "Boa sorte na apresentação da PAP." : dias.Value == 1 ? "dia para a apresentação da PAP" : "dias para a apresentação da PAP", 14, "TextoSuave"));
            }
            else
            {
                c1.Children.Add(Texto("Apresentação", 18, "Texto", FontWeights.SemiBold, true));
                var t = Texto("Ainda não está marcada. Marca-a no calendário da Equipa, com o tipo \"Apresentação\".", 14, "TextoSuave");
                t.Margin = new Thickness(0, 6, 0, 0);
                c1.Children.Add(t);
            }
            g.Children.Add(CartaoInterativo(c1, () => IrParaEquipa("calendario"), "Contagem para a apresentação"));

            // Próximos eventos
            var c2 = new StackPanel();
            c2.Children.Add(Texto("A seguir", 16, "Texto", FontWeights.SemiBold, true));
            var prox = Calendario.Proximos(Dados.Eventos, AgoraUtc, 3);
            if (prox.Count == 0) c2.Children.Add(EstadoVazio("calendar-off", "Nada marcado para os próximos dias."));
            foreach (var ev in prox)
            {
                var l = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
                l.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = CorTipo(ev.Tipo), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, 10, 0) });
                var tx = new StackPanel();
                tx.Children.Add(Texto(ev.Titulo, 14, "Texto", FontWeights.SemiBold));
                tx.Children.Add(Texto(Maiuscula(Lisboa.DeUtc(ev.InicioUtc).ToString("ddd, d MMM", Pt)) + " · " + Horas(ev), 13, "TextoSuave"));
                l.Children.Add(tx);
                c2.Children.Add(l);
            }
            g.Children.Add(CartaoInterativo(c2, () => IrParaEquipa("calendario"), "Próximos eventos"));

            // Tarefas a acabar
            var c3 = new StackPanel();
            c3.Children.Add(Texto("Tarefas a acabar", 16, "Texto", FontWeights.SemiBold, true));
            var tarefas = Calendario.AAcabar(Dados.Tarefas, AgoraUtc);
            if (tarefas.Count == 0) c3.Children.Add(EstadoVazio("circle-check", "Nenhuma tarefa com prazo perto."));
            foreach (var t in tarefas.Take(4))
            {
                bool atrasada = Calendario.Atrasada(t, AgoraUtc);
                var l = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
                var prazo = atrasada ? EtiquetaAtrasada(t) : Texto("Até " + t.Prazo.Value.ToString("d MMM", Pt), 13, "TextoSuave");
                prazo.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(prazo, Dock.Right);
                l.Children.Add(prazo);
                var nome = Texto(t.Titulo, 14, "Texto");
                nome.TextTrimming = TextTrimming.CharacterEllipsis;
                nome.TextWrapping = TextWrapping.NoWrap;
                nome.Margin = new Thickness(0, 0, 10, 0);
                l.Children.Add(nome);
                c3.Children.Add(l);
            }
            if (tarefas.Count > 4) c3.Children.Add(Margem(Texto("e mais " + (tarefas.Count - 4) + "…", 13, "TextoSuave"), 8));
            g.Children.Add(CartaoInterativo(c3, () => IrParaEquipa("tarefas"), "Tarefas a acabar"));

            root.Children.Add(g);
            return root;
        }

        /// <summary>
        /// Só para testes automáticos (PRIMETECH_HUB_SEGUNDO_PLANO=1 e PRIMETECH_HUB_EQUIPA_EXEMPLO=1): mostra a Equipa
        /// com dados de exemplo, só para ver (sem servidor e sem nada guardado).
        /// </summary>
        private void CarregarExemploEquipa()
        {
            var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid();
            var hoje = HojeLisboa;
            _quem = new SessaoGuardada { Nome = "Sebastião Torres", Email = "exemplo@exemplo.pt", UserId = a };
            _dadosEquipa = new EquipaDados
            {
                Membros = { new Membro { Id = c, Nome = "António Vítor" }, new Membro { Id = b, Nome = "David Exemplo" }, new Membro { Id = a, Nome = "Sebastião Torres" } },
                Eventos =
                {
                    new EquipaEvento { Titulo = "Rever os slides", Tipo = TipoEvento.Reuniao, InicioUtc = Lisboa.ParaUtc(hoje.AddDays(1).AddHours(15)), FimUtc = Lisboa.ParaUtc(hoje.AddDays(1).AddHours(16)), Local = "Discord", Participantes = { a, b, c } },
                    new EquipaEvento { Titulo = "Entregar o relatório", Tipo = TipoEvento.Entrega, DiaTodo = true, InicioUtc = Lisboa.ParaUtc(hoje.AddDays(3)) },
                    new EquipaEvento { Titulo = "Ensaio geral", Tipo = TipoEvento.Outro, InicioUtc = Lisboa.ParaUtc(hoje.AddDays(3).AddHours(18)), Participantes = { a, c } },
                    new EquipaEvento { Titulo = "Apresentação da PAP", Tipo = TipoEvento.Apresentacao, InicioUtc = Lisboa.ParaUtc(hoje.AddDays(34).AddHours(10)), Local = "Escola", Participantes = { a, b, c } },
                },
                Tarefas =
                {
                    new EquipaTarefa { Titulo = "Acabar o estudo económico", Estado = EstadoTarefa.EmCurso, Responsavel = b, Prazo = hoje.AddDays(-1) },
                    new EquipaTarefa { Titulo = "Gravar o vídeo da app", Responsavel = a, Prazo = hoje.AddDays(4) },
                    new EquipaTarefa { Titulo = "Imprimir os guiões", Responsavel = c, Prazo = hoje.AddDays(30) },
                    new EquipaTarefa { Titulo = "Logótipo final", Estado = EstadoTarefa.Feito, Responsavel = a },
                },
                Avisos =
                {
                    new EquipaAviso { Texto = "A reunião de quinta passou para as 15h.", CriadoPor = b, CriadoEmUtc = DateTime.UtcNow.AddHours(-2) },
                    new EquipaAviso { Texto = "Já está a versão nova da apresentação no Hub.", CriadoPor = a, CriadoEmUtc = DateTime.UtcNow.AddDays(-1) },
                },
                LidoEmUtc = DateTime.UtcNow,
            };
            _conta = EstadoConta.ComConta; // sem _equipa: os botões de mudar ficam desligados
            AtualizarConta();
        }

        private static T Margem<T>(T el, double cima) where T : FrameworkElement
        {
            el.Margin = new Thickness(0, cima, 0, 0);
            return el;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using PrimeTechHub.Core;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// O projeto como uma linha de autocarro: uma paragem por cada parte, que sobe de nível de "feito" para "em curso" e "por fazer".
    /// O autocarro anda uma vez, ao abrir, até onde o projeto vai. O estado de cada paragem vê-se pela forma e não só pela cor.
    /// </summary>
    internal sealed class LinhaProjeto : StackPanel
    {
        private const double Altura = 96, Fundo = 80, Degrau = 22, Margem = 22;

        private readonly Percurso _percurso;
        private readonly Canvas _tela = new Canvas { Height = Altura };
        private readonly Path _estrada, _andado;
        private readonly RectangleGeometry _corte = new RectangleGeometry();
        private readonly Border _autocarro;
        private readonly TranslateTransform _lugar = new TranslateTransform();
        private readonly List<Button> _paragens = new List<Button>();
        private readonly TextBlock _legenda;
        private readonly string _legendaNormal;
        private List<Point> _caminho = new List<Point>();
        private List<Point> _pontos = new List<Point>();

        private static readonly DependencyProperty ProgressoProperty = DependencyProperty.Register("Progresso", typeof(double), typeof(LinhaProjeto),
            new PropertyMetadata(0.0, (o, e) => ((LinhaProjeto)o).PorAutocarro()));

        public LinhaProjeto(Percurso percurso, Action<StatusRow> aoCarregar)
        {
            _percurso = percurso;
            _estrada = new Path { Stroke = new SolidColorBrush(Color.FromRgb(0x3A, 0x55, 0x7C)), StrokeThickness = 4, StrokeLineJoin = PenLineJoin.Round };
            _andado = new Path { Stroke = Pincel("Destaque"), StrokeThickness = 4, StrokeLineJoin = PenLineJoin.Round, Clip = _corte };
            _tela.Children.Add(_estrada);
            _tela.Children.Add(_andado);

            foreach (var linha in percurso.Paragens)
            {
                var b = Paragem(linha);
                b.Click += (s, e) => aoCarregar(linha);
                _paragens.Add(b);
                _tela.Children.Add(b);
            }

            _autocarro = new Border
            {
                Width = 30, Height = 26, CornerRadius = new CornerRadius(8),
                Background = Pincel("Destaque"),
                Child = new IconeVetor { Nome = "bus", Tamanho = 20, Foreground = Pincel("SobreDestaque") },
                RenderTransform = _lugar,
                IsHitTestVisible = false,
            };
            _tela.Children.Add(_autocarro);

            // Um só Tab para a linha toda; dentro dela anda-se com as setas.
            KeyboardNavigation.SetTabNavigation(_tela, KeyboardNavigationMode.Once);
            KeyboardNavigation.SetDirectionalNavigation(_tela, KeyboardNavigationMode.Contained);
            Children.Add(_tela);

            _legendaNormal = percurso.Autocarro >= 0 ? "O projeto vai em «" + percurso.Paragens[percurso.Autocarro].Parte + "». Carrega numa paragem para ver tudo." : "";
            _legenda = new TextBlock { Text = _legendaNormal, FontSize = 14, Foreground = Pincel("Texto"), Margin = new Thickness(0, 10, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            Children.Add(_legenda);

            _tela.SizeChanged += (s, e) => { if (e.WidthChanged) Tracar(e.NewSize.Width); };
        }

        /// <summary>Leva o autocarro até à sua paragem: a andar, ou logo lá.</summary>
        public void Andar(bool animar, int atrasoMs = 0)
        {
            if (animar && Anim.Ligadas) Anim.Para(this, ProgressoProperty, 1, 950, atrasoMs);
            else SetValue(ProgressoProperty, 1.0);
        }

        private static Brush Pincel(string chave) => (Brush)Application.Current.Resources[chave];

        private Button Paragem(StatusRow linha)
        {
            var cresce = new ScaleTransform(1, 1);
            var sinal = new Grid { Width = 20, Height = 20, RenderTransform = cresce, RenderTransformOrigin = new Point(0.5, 0.5) };
            var fundo = new SolidColorBrush(Color.FromRgb(0x0E, 0x1F, 0x36));
            if (linha.Nivel == StatusLevel.Feito)
            {
                sinal.Children.Add(new Ellipse { Fill = Pincel("Verde") });
                sinal.Children.Add(new IconeVetor { Nome = "check", Tamanho = 14, Traco = 3, Foreground = Pincel("SobreDestaque") });
            }
            else if (linha.Nivel == StatusLevel.EmCurso)
            {
                sinal.Children.Add(new Ellipse { Fill = fundo, Stroke = Pincel("Amarelo"), StrokeThickness = 3 });
                sinal.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = Pincel("Amarelo") });
            }
            else sinal.Children.Add(new Ellipse { Fill = fundo, Stroke = Pincel("ContornoRato"), StrokeThickness = 2 });

            var b = new Button
            {
                Template = (ControlTemplate)Application.Current.Resources["ModeloSimples"],
                FocusVisualStyle = (Style)Application.Current.Resources["AnelFocoPastilha"],
                Width = 36, Height = 36,
                Content = new Grid { Background = Brushes.Transparent, Children = { sinal } },
            };
            string texto = linha.Parte + ": " + linha.Estado.ToLower();
            AutomationProperties.SetName(b, texto);
            void Realcar(bool sim)
            {
                _legenda.Text = sim ? texto + (string.IsNullOrEmpty(linha.Notas) ? "" : " · " + linha.Notas) : _legendaNormal;
                Anim.Para(cresce, ScaleTransform.ScaleXProperty, sim ? 1.3 : 1, 140);
                Anim.Para(cresce, ScaleTransform.ScaleYProperty, sim ? 1.3 : 1, 140);
            }
            b.MouseEnter += (s, e) => Realcar(true);
            b.MouseLeave += (s, e) => Realcar(false);
            b.GotKeyboardFocus += (s, e) => Realcar(true);
            b.LostKeyboardFocus += (s, e) => { if (!b.IsMouseOver) Realcar(false); };
            return b;
        }

        /// <summary>Desenha a linha à medida da largura: segue a direito e sobe em diagonal quando o estado muda.</summary>
        private void Tracar(double largura)
        {
            int n = _percurso.Paragens.Count;
            if (n == 0 || largura <= 2 * Margem) return;
            var niveis = _percurso.Paragens.Select(p => p.Nivel).Distinct().ToList();
            _pontos = _percurso.Paragens.Select((p, i) => new Point(
                n == 1 ? Margem : Margem + i * (largura - 2 * Margem) / (n - 1),
                Fundo - Degrau * niveis.IndexOf(p.Nivel))).ToList();

            _caminho = new List<Point> { new Point(0, _pontos[0].Y) };
            for (int i = 0; i < n; i++)
            {
                _caminho.Add(_pontos[i]);
                if (i + 1 >= n || _pontos[i + 1].Y == _pontos[i].Y) continue;
                double meio = (_pontos[i].X + _pontos[i + 1].X) / 2;
                double metade = Math.Min(Degrau / 2, (_pontos[i + 1].X - _pontos[i].X) / 4);
                _caminho.Add(new Point(meio - metade, _pontos[i].Y));
                _caminho.Add(new Point(meio + metade, _pontos[i + 1].Y));
            }
            _caminho.Add(new Point(largura, _pontos[n - 1].Y));

            var g = new PathGeometry(new[] { new PathFigure(_caminho[0], new[] { new PolyLineSegment(_caminho.Skip(1), true) }, false) });
            g.Freeze();
            _estrada.Data = _andado.Data = g;
            for (int i = 0; i < n; i++)
            {
                Canvas.SetLeft(_paragens[i], _pontos[i].X - 18);
                Canvas.SetTop(_paragens[i], _pontos[i].Y - 18);
            }
            PorAutocarro();
        }

        private void PorAutocarro()
        {
            if (_pontos.Count == 0 || _percurso.Autocarro < 0) return;
            double x = _pontos[_percurso.Autocarro].X * (double)GetValue(ProgressoProperty);
            _corte.Rect = new Rect(0, 0, x, Altura);
            _lugar.X = Math.Max(0, x - 15);
            _lugar.Y = AlturaEm(x) - 41;
        }

        private double AlturaEm(double x)
        {
            for (int i = 1; i < _caminho.Count; i++)
            {
                Point a = _caminho[i - 1], b = _caminho[i];
                if (x > b.X) continue;
                return b.X <= a.X ? b.Y : a.Y + (b.Y - a.Y) * (x - a.X) / (b.X - a.X);
            }
            return _caminho[_caminho.Count - 1].Y;
        }
    }
}

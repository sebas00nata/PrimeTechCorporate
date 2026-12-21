using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// O «P» da PrimeTech em vetor, feito de um só traço grosso (como uma estrada), por isso dá para o desenhar aos poucos.
    /// As medidas são as do logótipo oficial (site-empresa/img/favicon.svg, grelha de 1024).
    /// </summary>
    internal sealed class MarcaP : FrameworkElement
    {
        private const double Grelha = 1024, Grossura = 160;
        // Comprimentos dos dois troços: o escuro (haste e topo) e o azul (a curva de volta).
        private static readonly double Escuro = 496 + 164 + 2 * Math.PI * 142 / 2, Azul = 98 + 114 + Math.PI * 142 / 2;

        private static readonly Geometry TracoEscuro = Congelar("M288,863 V367 A142,142 0 0 1 430,225 H594 A142,142 0 0 1 736,367");
        private static readonly Geometry TracoAzul = Congelar("M736,365 V465 A142,142 0 0 1 594,607 H480");
        private static readonly Brush CorEscura = Pincel(new SolidColorBrush(Color.FromRgb(0x0E, 0x1C, 0x2B)));
        private static readonly Brush CorPorPintar = Pincel(new SolidColorBrush(Color.FromRgb(0xDC, 0xE4, 0xEE)));
        private static readonly Brush CorAzul = Pincel(new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = new Point(0, 367),
            EndPoint = new Point(0, 687),
            GradientStops =
            {
                new GradientStop(Color.FromRgb(0x0E, 0x1C, 0x2B), 0),
                new GradientStop(Color.FromRgb(0x03, 0x99, 0xCC), 0.47),
                new GradientStop(Color.FromRgb(0x38, 0xBD, 0xF8), 1),
            },
        });

        public static readonly DependencyProperty ProgressoProperty = DependencyProperty.Register(nameof(Progresso), typeof(double), typeof(MarcaP),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>Quanto do «P» está pintado (0 a 1). O resto vê-se a cinzento claro.</summary>
        public double Progresso { get => (double)GetValue(ProgressoProperty); set => SetValue(ProgressoProperty, value); }

        protected override void OnRender(DrawingContext dc)
        {
            double e = Math.Min(RenderSize.Width, RenderSize.Height) / Grelha;
            dc.PushTransform(new ScaleTransform(e, e));
            double andado = Math.Max(0, Math.Min(1, Progresso)) * (Escuro + Azul);
            if (Progresso < 1)
            {
                dc.DrawGeometry(null, new Pen(CorPorPintar, Grossura), TracoEscuro);
                dc.DrawGeometry(null, new Pen(CorPorPintar, Grossura), TracoAzul);
            }
            Troco(dc, CorAzul, TracoAzul, andado - Escuro, Azul);
            Troco(dc, CorEscura, TracoEscuro, andado, Escuro);
            dc.Pop();
        }

        private static void Troco(DrawingContext dc, Brush cor, Geometry g, double andado, double comprimento)
        {
            if (andado <= 0) return;
            var caneta = new Pen(cor, Grossura);
            if (andado < comprimento) caneta.DashStyle = new DashStyle(new[] { andado / Grossura, 100.0 }, 0);
            if (andado < comprimento) caneta.DashCap = PenLineCap.Flat;
            dc.DrawGeometry(null, caneta, g);
        }

        protected override AutomationPeer OnCreateAutomationPeer() => null;

        private static Geometry Congelar(string d) { var g = Geometry.Parse(d); g.Freeze(); return g; }
        private static Brush Pincel(Brush b) { b.Freeze(); return b; }
    }
}

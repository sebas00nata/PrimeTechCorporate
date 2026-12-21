using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;
using PrimeTechHub.Core;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Um ícone desenhado em vetor (Core/IconesDados.cs): igual no Windows 10 e no 11 e nítido em qualquer escala.
    /// A cor é a do texto à volta (Foreground herda), por isso muda com o botão onde está.
    /// </summary>
    public sealed class IconeVetor : FrameworkElement
    {
        private const double Grelha = 24;
        private static readonly Dictionary<string, Geometry> Guardados = new Dictionary<string, Geometry>();

        public static readonly DependencyProperty NomeProperty = DependencyProperty.Register(nameof(Nome), typeof(string), typeof(IconeVetor),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty TamanhoProperty = DependencyProperty.Register(nameof(Tamanho), typeof(double), typeof(IconeVetor),
            new FrameworkPropertyMetadata(20.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty TracoProperty = DependencyProperty.Register(nameof(Traco), typeof(double), typeof(IconeVetor),
            new FrameworkPropertyMetadata(1.75, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(IconeVetor),
            new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

        public IconeVetor()
        {
            VerticalAlignment = VerticalAlignment.Center;
            HorizontalAlignment = HorizontalAlignment.Center;
        }

        public string Nome { get => (string)GetValue(NomeProperty); set => SetValue(NomeProperty, value); }
        public double Tamanho { get => (double)GetValue(TamanhoProperty); set => SetValue(TamanhoProperty, value); }

        /// <summary>Espessura do traço na grelha de 24 (os ícones pequenos pedem um traço um pouco mais grosso).</summary>
        public double Traco { get => (double)GetValue(TracoProperty); set => SetValue(TracoProperty, value); }

        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

        protected override Size MeasureOverride(Size disponivel) => new Size(Tamanho, Tamanho);

        protected override void OnRender(DrawingContext dc)
        {
            var g = Geometria(Nome);
            if (g == null) return;
            double lado = Math.Min(RenderSize.Width, RenderSize.Height);
            var caneta = new Pen(Foreground, Traco) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            dc.PushTransform(new ScaleTransform(lado / Grelha, lado / Grelha));
            dc.DrawGeometry(null, caneta, g);
            dc.Pop();
        }

        /// <summary>Só desenho: os leitores de ecrã leem o nome do botão, não o ícone.</summary>
        protected override AutomationPeer OnCreateAutomationPeer() => null;

        private static Geometry Geometria(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return null;
            if (Guardados.TryGetValue(nome, out var g)) return g;
            if (!IconesDados.Tracos.TryGetValue(nome, out var tracos)) return Guardados[nome] = null;
            var grupo = new GeometryGroup();
            foreach (var d in tracos) grupo.Children.Add(Geometry.Parse(d));
            grupo.Freeze();
            return Guardados[nome] = grupo;
        }
    }
}

using System;
using System.Windows;
using System.Windows.Media;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Pequenas reações para usar nos estilos (App.xaml), ligadas a um estado do controlo:
    /// aparecer, ceder ao carregar e avançar. Passam todas pelo Anim, por isso respeitam o Windows sem animações.
    /// </summary>
    public static class Reage
    {
        /// <summary>true = aparece; false = some. No estilo, começa com Opacity="0".</summary>
        public static readonly DependencyProperty VisivelProperty = Registar("Visivel", (el, sim) =>
        {
            if (el.IsLoaded) Anim.Para(el, UIElement.OpacityProperty, sim ? 1 : 0, sim ? 120 : 180);
            else el.Opacity = sim ? 1 : 0;
        });

        /// <summary>Enquanto se carrega, encolhe para 97 %.</summary>
        public static readonly DependencyProperty PremidoProperty = Registar("Premido", (el, sim) =>
        {
            var t = el.RenderTransform as ScaleTransform;
            if (t == null || t.IsFrozen)
            {
                el.RenderTransform = t = new ScaleTransform(1, 1);
                el.RenderTransformOrigin = new Point(0.5, 0.5);
            }
            Anim.Para(t, ScaleTransform.ScaleXProperty, sim ? 0.97 : 1, sim ? 70 : 160);
            Anim.Para(t, ScaleTransform.ScaleYProperty, sim ? 0.97 : 1, sim ? 70 : 160);
        });

        /// <summary>A bola do interruptor: anda 16 px para a direita quando está ligado.</summary>
        public static readonly DependencyProperty AvancaProperty = Registar("Avanca", (el, sim) =>
        {
            var t = el.RenderTransform as TranslateTransform;
            if (t == null || t.IsFrozen) el.RenderTransform = t = new TranslateTransform();
            if (el.IsLoaded) Anim.Para(t, TranslateTransform.XProperty, sim ? 16 : 0, 180);
            else t.X = sim ? 16 : 0;
        });

        /// <summary>Marca uma caixa com erro (contorno vermelho). O texto do erro aparece ao lado: nunca é só a cor.</summary>
        public static readonly DependencyProperty ErroProperty = Registar("Erro", (el, sim) => { });

        public static void SetVisivel(DependencyObject o, bool v) => o.SetValue(VisivelProperty, v);
        public static bool GetVisivel(DependencyObject o) => (bool)o.GetValue(VisivelProperty);
        public static void SetPremido(DependencyObject o, bool v) => o.SetValue(PremidoProperty, v);
        public static bool GetPremido(DependencyObject o) => (bool)o.GetValue(PremidoProperty);
        public static void SetAvanca(DependencyObject o, bool v) => o.SetValue(AvancaProperty, v);
        public static bool GetAvanca(DependencyObject o) => (bool)o.GetValue(AvancaProperty);
        public static void SetErro(DependencyObject o, bool v) => o.SetValue(ErroProperty, v);
        public static bool GetErro(DependencyObject o) => (bool)o.GetValue(ErroProperty);

        private static DependencyProperty Registar(string nome, Action<FrameworkElement, bool> muda) =>
            DependencyProperty.RegisterAttached(nome, typeof(bool), typeof(Reage),
                new PropertyMetadata(false, (o, e) => { if (o is FrameworkElement el) muda(el, (bool)e.NewValue); }));
    }
}

using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Animações curtas (150–250 ms) e só de entrada ou transição: nada em ciclo, nada a brilhar.
    /// Se o Windows tiver as animações desligadas, tudo aparece logo.
    /// </summary>
    internal static class Anim
    {
        public static bool Ligadas => SystemParameters.ClientAreaAnimation;

        private static readonly IEasingFunction Suave = Freeze(new CubicEase { EasingMode = EasingMode.EaseOut });

        private static IEasingFunction Freeze(CubicEase e) { e.Freeze(); return e; }

        /// <summary>Aparece a subir um pouco (opacidade 0→1, 10 px→0).</summary>
        public static void Entrar(UIElement el, int atrasoMs = 0, double dy = 10, int ms = 220)
        {
            if (!Ligadas) { el.Opacity = 1; return; }
            // Os cartões já têm o seu TranslateTransform (sobem com o rato): usa esse, para não lhes tirar o efeito.
            var proprio = el.RenderTransform as TranslateTransform;
            bool reutiliza = proprio != null && !proprio.IsFrozen;
            var t = reutiliza ? proprio : new TranslateTransform(0, dy);
            if (!reutiliza) el.RenderTransform = t;
            el.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(atrasoMs);
            var dur = new Duration(TimeSpan.FromMilliseconds(ms));

            var fade = new DoubleAnimation(0, 1, dur) { BeginTime = begin, EasingFunction = Suave };
            var move = new DoubleAnimation(dy, 0, dur) { BeginTime = begin, EasingFunction = Suave };
            // No fim, larga as animações (o elemento fica com os valores finais e deixa de pesar no desenho).
            fade.Completed += (s, e) => { el.BeginAnimation(UIElement.OpacityProperty, null); el.Opacity = 1; };
            // (O transform do cartão fica: a animação acabada segura o 0 até o rato a trocar.)
            if (!reutiliza) move.Completed += (s, e) => { el.RenderTransform = Transform.Identity; };
            el.BeginAnimation(UIElement.OpacityProperty, fade);
            t.BeginAnimation(TranslateTransform.YProperty, move);
        }

        /// <summary>Anima uma propriedade double até um valor.</summary>
        public static void Para(Animatable alvo, DependencyProperty prop, double valor, int ms = 220)
        {
            if (!Ligadas) { alvo.BeginAnimation(prop, null); alvo.SetValue(prop, valor); return; }
            alvo.BeginAnimation(prop, new DoubleAnimation(valor, new Duration(TimeSpan.FromMilliseconds(ms))) { EasingFunction = Suave });
        }

        public static void Para(UIElement alvo, DependencyProperty prop, double valor, int ms = 220)
        {
            if (!Ligadas) { alvo.BeginAnimation(prop, null); alvo.SetValue(prop, valor); return; }
            alvo.BeginAnimation(prop, new DoubleAnimation(valor, new Duration(TimeSpan.FromMilliseconds(ms))) { EasingFunction = Suave });
        }

        /// <summary>Um número que sobe de 0 até ao valor, uma só vez (abranda no fim). Sem animações, aparece logo.</summary>
        public static void Contar(System.Windows.Controls.TextBlock t, int ate, int ms = 400)
        {
            t.Text = ate.ToString();
            if (!Ligadas || ate <= 0) return;
            t.Text = "0";
            var inicio = DateTime.UtcNow;
            var relogio = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
            relogio.Tick += (s, e) =>
            {
                double p = Math.Min(1, (DateTime.UtcNow - inicio).TotalMilliseconds / ms);
                double suave = 1 - Math.Pow(1 - p, 3);
                t.Text = ((int)Math.Round(ate * suave)).ToString();
                if (p >= 1) relogio.Stop();
            };
            relogio.Start();
        }

        /// <summary>Muda a cor de um pincel (que não pode estar congelado).</summary>
        public static void Cor(SolidColorBrush pincel, Color cor, int ms = 150)
        {
            if (!Ligadas) { pincel.BeginAnimation(SolidColorBrush.ColorProperty, null); pincel.Color = cor; return; }
            pincel.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(cor, new Duration(TimeSpan.FromMilliseconds(ms))) { EasingFunction = Suave });
        }
    }
}

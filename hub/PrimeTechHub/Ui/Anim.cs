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
        /// <summary>As animações do Windows (Definições > Acessibilidade > Efeitos visuais). A variável serve para testar sem mexer no Windows.</summary>
        public static bool Ligadas => SystemParameters.ClientAreaAnimation && !SemAnimacoes;

        private static readonly bool SemAnimacoes = Environment.GetEnvironmentVariable("PRIMETECH_HUB_SEM_ANIMACOES") == "1";

        private static readonly IEasingFunction Suave = Freeze(new CubicEase { EasingMode = EasingMode.EaseOut });

        private static IEasingFunction Freeze(CubicEase e) { e.Freeze(); return e; }

        /// <summary>A entrada que está a decorrer num elemento.</summary>
        private static readonly DependencyProperty AtualProperty = DependencyProperty.RegisterAttached("Atual", typeof(object), typeof(Anim));

        /// <summary>Aparece a deslizar um pouco até ao seu lugar (opacidade 0→1). <paramref name="dx"/> e <paramref name="dy"/>: de onde vem.</summary>
        public static void Entrar(UIElement el, int atrasoMs = 0, double dy = 10, int ms = 220, double dx = 0)
        {
            if (!Ligadas) { el.BeginAnimation(UIElement.OpacityProperty, null); el.Opacity = 1; return; }
            // Os cartões já têm o seu TranslateTransform (sobem com o rato): usa esse, para não lhes tirar o efeito.
            var proprio = el.RenderTransform as TranslateTransform;
            bool reutiliza = proprio != null && !proprio.IsFrozen;
            var t = reutiliza ? proprio : new TranslateTransform(dx, dy);
            if (!reutiliza) el.RenderTransform = t;
            el.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(atrasoMs);
            var dur = new Duration(TimeSpan.FromMilliseconds(ms));

            // O fim de uma animação chega mesmo que outra (a de sair) já a tenha substituído: só conta se ainda for esta.
            var esta = new object();
            el.SetValue(AtualProperty, esta);
            var fade = new DoubleAnimation(0, 1, dur) { BeginTime = begin, EasingFunction = Suave };
            var move = new DoubleAnimation(dy, 0, dur) { BeginTime = begin, EasingFunction = Suave };
            // No fim, larga as animações (o elemento fica com os valores finais e deixa de pesar no desenho).
            fade.Completed += (s, e) =>
            {
                if (el.GetValue(AtualProperty) != esta) return;
                el.BeginAnimation(UIElement.OpacityProperty, null);
                el.Opacity = 1;
            };
            // (O transform do cartão fica: a animação acabada segura o 0 até o rato a trocar.)
            if (!reutiliza) move.Completed += (s, e) => { if (el.RenderTransform == t) el.RenderTransform = Transform.Identity; };
            el.BeginAnimation(UIElement.OpacityProperty, fade);
            t.BeginAnimation(TranslateTransform.YProperty, move);
            if (dx != 0) t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, 0, dur) { BeginTime = begin, EasingFunction = Suave });
        }

        /// <summary>Já está no lugar novo, mas vê-se a vir do antigo, a (<paramref name="dx"/>, <paramref name="dy"/>) dali.</summary>
        public static void Viajar(UIElement el, double dx, double dy, int ms)
        {
            if (!Ligadas) return;
            var t = new TranslateTransform();
            el.RenderTransform = t;
            var dur = new Duration(TimeSpan.FromMilliseconds(ms));
            var y = new DoubleAnimation(dy, 0, dur) { EasingFunction = Suave };
            y.Completed += (s, e) => { if (el.RenderTransform == t) el.RenderTransform = Transform.Identity; };
            t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, 0, dur) { EasingFunction = Suave });
            t.BeginAnimation(TranslateTransform.YProperty, y);
        }

        /// <summary>Some a deslizar um pouco; no fim corre <paramref name="depois"/>. Sem animações, corre logo.</summary>
        public static void Sair(UIElement el, double dx, double dy, int ms, Action depois)
        {
            if (!Ligadas) { depois(); return; }
            var t = new TranslateTransform();
            el.RenderTransform = t;
            el.ClearValue(AtualProperty);
            var dur = new Duration(TimeSpan.FromMilliseconds(ms));
            var fade = new DoubleAnimation(0, dur) { EasingFunction = Suave };
            fade.Completed += (s, e) => depois();
            el.BeginAnimation(UIElement.OpacityProperty, fade);
            if (dx != 0) t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, dur) { EasingFunction = Suave });
            if (dy != 0) t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(dy, dur) { EasingFunction = Suave });
        }

        /// <summary>Anima uma propriedade double até um valor; no fim corre <paramref name="depois"/>. Sem animações, fica logo com o valor.</summary>
        public static void Para(IAnimatable alvo, DependencyProperty prop, double valor, int ms = 220, int atrasoMs = 0, Action depois = null)
        {
            if (!Ligadas)
            {
                alvo.BeginAnimation(prop, null);
                ((DependencyObject)alvo).SetValue(prop, valor);
                depois?.Invoke();
                return;
            }
            var a = new DoubleAnimation(valor, new Duration(TimeSpan.FromMilliseconds(ms))) { EasingFunction = Suave, BeginTime = TimeSpan.FromMilliseconds(atrasoMs) };
            if (depois != null) a.Completed += (s, e) => depois();
            alvo.BeginAnimation(prop, a);
        }

        private static readonly DependencyProperty RolarProperty = DependencyProperty.RegisterAttached("Rolar", typeof(double), typeof(Anim),
            new PropertyMetadata(0.0, (o, e) => ((System.Windows.Controls.ScrollViewer)o).ScrollToVerticalOffset((double)e.NewValue)));

        private static readonly DependencyProperty LargarProperty = DependencyProperty.RegisterAttached("Largar", typeof(Action), typeof(Anim));

        /// <summary>Desliza a página até uma altura. Se a pessoa mexer na roda entretanto, larga-a onde estiver.</summary>
        public static void Rolar(System.Windows.Controls.ScrollViewer s, double ate, int ms = 320)
        {
            PararRolar(s);
            if (!Ligadas) { s.ScrollToVerticalOffset(ate); return; }
            System.Windows.Input.MouseWheelEventHandler roda = (o, e) => PararRolar(s);
            void Largar()
            {
                s.PreviewMouseWheel -= roda;
                s.ClearValue(LargarProperty);
                // Fixa primeiro a altura atual: sem isto, largar a animação voltava ao valor de antes dela (o topo).
                s.SetValue(RolarProperty, s.GetValue(RolarProperty));
                s.BeginAnimation(RolarProperty, null);
            }
            Action largar = Largar;
            s.SetValue(LargarProperty, largar);
            s.PreviewMouseWheel += roda;
            var a = new DoubleAnimation(s.VerticalOffset, ate, new Duration(TimeSpan.FromMilliseconds(ms))) { EasingFunction = Suave };
            a.Completed += (o, e) => { if (ReferenceEquals(s.GetValue(LargarProperty), largar)) Largar(); };
            s.BeginAnimation(RolarProperty, a);
        }

        /// <summary>Se a página estiver a deslizar, pára onde está.</summary>
        public static void PararRolar(System.Windows.Controls.ScrollViewer s) => (s.GetValue(LargarProperty) as Action)?.Invoke();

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

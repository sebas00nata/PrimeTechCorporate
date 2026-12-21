using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Cartão que se carrega: é um botão (Tab, Enter e leitores de ecrã funcionam) com o aspeto de cartão.
    /// Com o rato por cima acende o contorno, o conteúdo sobe 3 px e uma luz suave segue o cursor; ao carregar, cede um pouco.
    /// O cartão em si nunca muda de sítio, para não fugir do rato e para as animações de página o poderem mover.
    /// </summary>
    internal sealed class Cartao : Button
    {
        private readonly SolidColorBrush _fundo, _contorno;
        private readonly Color _normalFundo, _normalContorno, _ratoFundo, _ratoContorno;
        private readonly TranslateTransform _sobe = new TranslateTransform();
        private readonly ScaleTransform _cede = new ScaleTransform(1, 1);
        private readonly RadialGradientBrush _luz;
        private readonly Border _zonaLuz;

        public Cartao(UIElement conteudo, string nomeAcessivel, double padding)
        {
            _normalFundo = Cor("Cartao");
            _normalContorno = Cor("LinhaForte");
            _ratoFundo = Cor("CartaoHover");
            _ratoContorno = Cor("Destaque");
            _fundo = new SolidColorBrush(_normalFundo);
            _contorno = new SolidColorBrush(_normalContorno);

            _luz = new RadialGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                RadiusX = 260,
                RadiusY = 260,
                GradientStops = { new GradientStop(Color.FromArgb(0x29, 0x38, 0xBD, 0xF8), 0), new GradientStop(Color.FromArgb(0, 0x38, 0xBD, 0xF8), 1) },
            };
            _zonaLuz = new Border { Background = _luz, CornerRadius = new CornerRadius(11), Opacity = 0, IsHitTestVisible = false };
            var dentro = new Border { Padding = new Thickness(padding), Child = conteudo, RenderTransform = _sobe };
            Content = new Border
            {
                Background = _fundo,
                BorderBrush = _contorno,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Child = new Grid { Children = { _zonaLuz, dentro } },
                RenderTransform = _cede,
                RenderTransformOrigin = new Point(0.5, 0.5),
            };

            var r = Application.Current.Resources;
            Template = (ControlTemplate)r["ModeloSimples"];
            FocusVisualStyle = (Style)r["AnelFocoCartao"];
            Foreground = (Brush)r["Texto"];
            Margin = new Thickness(8);
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            VerticalContentAlignment = VerticalAlignment.Stretch;
            AutomationProperties.SetName(this, nomeAcessivel);
        }

        private static Color Cor(string chave) => ((SolidColorBrush)Application.Current.Resources[chave]).Color;

        private void Acender(bool sim)
        {
            Anim.Cor(_contorno, sim ? _ratoContorno : _normalContorno);
            Anim.Cor(_fundo, sim ? _ratoFundo : _normalFundo);
            Anim.Para(_sobe, TranslateTransform.YProperty, sim ? -3 : 0, 160);
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            Acender(true);
            if (!Anim.Ligadas) return; // a luz é só movimento: sem animações, fica o contorno
            Iluminar(e);
            Anim.Para(_zonaLuz, OpacityProperty, 1, 160);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Anim.Ligadas) Iluminar(e);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            Acender(false);
            Anim.Para(_zonaLuz, OpacityProperty, 0, 200);
        }

        private void Iluminar(MouseEventArgs e)
        {
            var p = e.GetPosition(_zonaLuz);
            _luz.Center = p;
            _luz.GradientOrigin = p;
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnGotKeyboardFocus(e); Acender(true); }
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnLostKeyboardFocus(e); if (!IsMouseOver) Acender(false); }

        protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnIsPressedChanged(e);
            Anim.Para(_cede, ScaleTransform.ScaleXProperty, IsPressed ? 0.985 : 1, IsPressed ? 70 : 180);
            Anim.Para(_cede, ScaleTransform.ScaleYProperty, IsPressed ? 0.985 : 1, IsPressed ? 70 : 180);
        }
    }
}

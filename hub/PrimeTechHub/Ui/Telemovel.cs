using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Um telemóvel com ecrãs verdadeiros da app. Carregar no menu de baixo do ecrã muda de ecrã, como na app; noutro sítio, passa ao seguinte.
    /// Quem usa o teclado escolhe na lista ao lado: por isso o telemóvel não recebe o foco.
    /// </summary>
    internal sealed class Telemovel : Border
    {
        private const double Aro = 9;
        private readonly List<Image> _ecras = new List<Image>();
        private readonly double _largura;
        private int _atual;

        /// <summary>A pessoa escolheu um ecrã no próprio telemóvel.</summary>
        public event Action<int> Escolhido;

        /// <param name="caminhos">As imagens, pela ordem do menu da app (1080×2400).</param>
        /// <param name="pontosPorUnidade">A escala do Windows, para as imagens ficarem nítidas.</param>
        public Telemovel(IList<string> caminhos, double altura, double pontosPorUnidade)
        {
            double dentro = altura - 2 * Aro;
            _largura = Math.Round(dentro * 1080 / 2400);
            Height = altura;
            Width = _largura + 2 * Aro;
            Padding = new Thickness(Aro - 1);
            CornerRadius = new CornerRadius(34);
            Background = new SolidColorBrush(Color.FromRgb(0x03, 0x07, 0x0E));
            BorderBrush = (Brush)Application.Current.Resources["Contorno"];
            BorderThickness = new Thickness(1);
            Cursor = Cursors.Hand;
            var ecra = new Grid { Clip = new RectangleGeometry(new Rect(0, 0, _largura, dentro), 26, 26), Background = Brushes.Transparent };
            foreach (var c in caminhos)
            {
                var i = new Image { Stretch = Stretch.Fill, Visibility = _ecras.Count == 0 ? Visibility.Visible : Visibility.Hidden };
                Imagens.Por(i, c, (int)Math.Round(_largura * pontosPorUnidade));
                _ecras.Add(i);
                ecra.Children.Add(i);
            }
            Child = ecra;
            AutomationProperties.SetName(this, "Telemóvel com a app BussTrack");
            MouseLeftButtonUp += (s, e) =>
            {
                var p = e.GetPosition(ecra);
                // O menu da app: cinco separadores, dos quais só há imagem dos primeiros.
                int tab = p.Y / dentro > 0.87 ? (int)((p.X / _largura - 0.04) / 0.184) : (_atual + 1) % _ecras.Count;
                if (tab >= 0 && tab < _ecras.Count && tab != _atual) Escolhido?.Invoke(tab);
            };
        }

        /// <summary>O ecrã novo entra de lado, como na app.</summary>
        public void Mostrar(int qual)
        {
            if (qual == _atual) return;
            int sentido = qual > _atual ? 1 : -1;
            var sai = _ecras[_atual];
            var entra = _ecras[qual];
            _atual = qual;
            foreach (var e in _ecras) if (e != sai && e != entra) e.Visibility = Visibility.Hidden;
            entra.Visibility = Visibility.Visible;
            Panel.SetZIndex(entra, 1);
            Panel.SetZIndex(sai, 0);
            if (!Anim.Ligadas) { sai.Visibility = Visibility.Hidden; return; }
            var vai = new TranslateTransform();
            sai.RenderTransform = vai;
            Anim.Para(vai, TranslateTransform.XProperty, -sentido * _largura * 0.3, 280, 0, () => { if (_ecras[_atual] != sai) sai.Visibility = Visibility.Hidden; });
            Anim.Viajar(entra, sentido * _largura, 0, 280);
        }
    }
}

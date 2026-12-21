using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace PrimeTechHub.Ui
{
    /// <summary>A linha de erro dos painéis: ícone e texto a vermelho. Só aparece quando há um erro, e os leitores de ecrã leem-na logo.</summary>
    internal sealed class LinhaErro : DockPanel
    {
        private readonly TextBlock _texto = new TextBlock { FontSize = 14, TextWrapping = TextWrapping.Wrap };

        public LinhaErro(Brush cor)
        {
            Visibility = Visibility.Collapsed;
            _texto.Foreground = cor;
            var icone = new IconeVetor { Nome = "alert-circle", Tamanho = 18, Foreground = cor, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 8, 0) };
            SetDock(icone, Dock.Left);
            Children.Add(icone);
            Children.Add(_texto);
            AutomationProperties.SetLiveSetting(_texto, AutomationLiveSetting.Assertive);
        }

        public string Text { get => _texto.Text; set => _texto.Text = value; }

        public void Mostrar(string texto)
        {
            _texto.Text = texto;
            Visibility = Visibility.Visible;
            Anim.Entrar(this, 0, 4, 160);
            UIElementAutomationPeer.CreatePeerForElement(_texto)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}

using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>O tipo de uma nota: as informações saem sozinhas; os avisos ficam até serem fechados.</summary>
    internal enum TipoNota { Info, Aviso }

    /// <summary>
    /// Mensagens e perguntas dentro do Hub (em vez das janelas do Windows).
    /// As mensagens são notas no canto de baixo; as perguntas abrem no painel.
    /// </summary>
    public partial class MainWindow
    {
        private const int MaxNotas = 3;

        /// <summary>Mostra uma nota no canto de baixo, à direita.</summary>
        private void Mensagem(string texto, TipoNota tipo = TipoNota.Info)
        {
            // A mesma mensagem outra vez (por exemplo, carregar duas vezes no mesmo botão): fica só a mais recente.
            foreach (var igual in Notas.Children.OfType<Border>().Where(b => (string)b.Tag == texto).ToList()) Notas.Children.Remove(igual);
            // Para dar lugar, sai a informação mais antiga; um aviso por ler só sai se não houver mais nada.
            while (Notas.Children.Count >= MaxNotas)
                Notas.Children.Remove(Notas.Children.OfType<Border>().FirstOrDefault(b => (TipoNota)b.DataContext == TipoNota.Info) ?? Notas.Children[0]);

            bool aviso = tipo == TipoNota.Aviso;
            var linha = new DockPanel();
            var icone = Icone(aviso ? "alert-triangle" : "info-circle", 20, aviso ? "Aviso" : "Destaque");
            icone.VerticalAlignment = VerticalAlignment.Top;
            icone.Margin = new Thickness(0, 0, 12, 0);
            DockPanel.SetDock(icone, Dock.Left);
            linha.Children.Add(icone);

            var fechar = new Button { Style = (Style)FindResource("BotaoJanela"), Tag = "x", Width = 32, Height = 32, Margin = new Thickness(12, -6, -6, -6), VerticalAlignment = VerticalAlignment.Top, ToolTip = "Fechar" };
            AutomationProperties.SetName(fechar, "Fechar a mensagem");
            DockPanel.SetDock(fechar, Dock.Right);
            linha.Children.Add(fechar);

            var t = Texto(texto, 14, "Texto");
            AutomationProperties.SetLiveSetting(t, aviso ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
            linha.Children.Add(t);

            var nota = new Border
            {
                Tag = texto,
                DataContext = tipo,
                Background = new SolidColorBrush(Color.FromRgb(0x17, 0x23, 0x40)),
                BorderBrush = Res(aviso ? "Aviso" : "Contorno"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 12, 0, 0),
                Child = linha,
            };
            fechar.Click += (s, e) => TirarNota(nota);
            Notas.Children.Add(nota);
            DarLugarAsNotas();
            Anim.Entrar(nota, 0, 0, 220, 28);
            UIElementAutomationPeer.CreatePeerForElement(t)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);

            if (aviso) return;
            // Tempo para ler: 6 s, ou mais se o texto for comprido. Enquanto o rato ou o teclado lá estiver, não sai.
            var relogio = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(6, texto.Length / 14.0)) };
            relogio.Tick += (s, e) =>
            {
                if (nota.IsMouseOver || nota.IsKeyboardFocusWithin) { relogio.Interval = TimeSpan.FromSeconds(2); return; }
                relogio.Stop();
                TirarNota(nota);
            };
            relogio.Start();
        }

        private void TirarNota(Border nota)
        {
            if (!Notas.Children.Contains(nota) || !nota.IsHitTestVisible) return;
            nota.IsHitTestVisible = false;
            Anim.Sair(nota, 28, 0, 130, () => { Notas.Children.Remove(nota); DarLugarAsNotas(); });
        }

        /// <summary>
        /// O leitor (WebView2) desenha-se por cima de tudo o que é WPF e tapava as notas:
        /// com um documento aberto, encolhe por baixo enquanto houver alguma.
        /// </summary>
        private void DarLugarAsNotas()
        {
            double baixo = 0;
            if (LeitorAberto && Notas.Children.Count > 0)
            {
                Notas.Measure(new Size(Notas.MaxWidth, double.PositiveInfinity));
                baixo = Notas.DesiredSize.Height;
            }
            DocHost.Margin = new Thickness(0, 0, 0, baixo);
        }

        /// <summary>Faz uma pergunta no painel. Esc, carregar fora e «Cancelar» respondem que não.</summary>
        private Task<bool> Perguntar(string titulo, string texto, string sim)
        {
            var resposta = new TaskCompletionSource<bool>();
            var sp = new StackPanel();
            var t = Texto(titulo, 22, "Texto", FontWeights.SemiBold, true);
            t.Foreground = Brushes.White;
            sp.Children.Add(t);
            var frase = Texto(texto, 14, "TextoSuave");
            frase.Margin = new Thickness(0, 10, 0, 0);
            frase.LineHeight = 22;
            sp.Children.Add(frase);
            var ok = new Button { Style = (Style)FindResource("BotaoPrincipal"), Content = sim };
            var nao = new Button { Style = (Style)FindResource("BotaoSecundario"), Content = "Cancelar" };
            ok.Click += (s, e) => { resposta.TrySetResult(true); FecharPainel(); };
            nao.Click += (s, e) => FecharPainel();
            sp.Children.Add(Botoes(ok, nao));
            AbrirPainel(sp, 500, fechaFora: true, aoFechar: () => resposta.TrySetResult(false), primeiro: nao);
            return resposta.Task;
        }
    }
}

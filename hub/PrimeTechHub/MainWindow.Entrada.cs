using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// O arranque: o «P» pinta-se como uma estrada e voa para o seu lugar na barra lateral, enquanto o Início entra.
    /// Dura menos de 1 s, corre por cima do Hub já construído (nada espera por ele) e um clique ou uma tecla saltam-no.
    /// </summary>
    public partial class MainWindow
    {
        private bool _entradaPorComecar = true, _entradaSaltada;

        /// <summary>Ainda se está a ver o arranque por cima do Hub.</summary>
        private bool EntradaPorCima => Entrada.Visibility == Visibility.Visible && Entrada.IsHitTestVisible;

        /// <summary>Começa quando o Início já está construído por baixo.</summary>
        private void ComecarEntrada()
        {
            if (!_entradaPorComecar) return;
            _entradaPorComecar = false;
            if (_entradaSaltada || !Anim.Ligadas) { AcabarEntrada(); _linha?.Andar(false); return; }
            Anim.Para(EntradaP, MarcaP.ProgressoProperty, 1, 480, 0, PassarAoHub);
        }

        private void PassarAoHub()
        {
            if (!EntradaPorCima) return; // saltou-se entretanto
            Entrada.IsHitTestVisible = false;
            Entrada.Background = null;
            EntradaCartao.Background = EntradaCartao.BorderBrush = null;
            Anim.Para(EntradaTextos, OpacityProperty, 0, 90);

            // Do meio do ecrã até ao logótipo da barra lateral.
            var de = EntradaCaixa.TransformToAncestor(this).TransformBounds(new Rect(EntradaCaixa.RenderSize));
            var ate = MarcaCaixa.TransformToAncestor(this).TransformBounds(new Rect(MarcaCaixa.RenderSize));
            var escala = new ScaleTransform(1, 1);
            var anda = new TranslateTransform();
            EntradaCaixa.RenderTransform = new TransformGroup { Children = { escala, anda } };
            MarcaCaixa.Opacity = 0;
            Anim.Para(escala, ScaleTransform.ScaleXProperty, ate.Width / de.Width, 340);
            Anim.Para(escala, ScaleTransform.ScaleYProperty, ate.Height / de.Height, 340);
            Anim.Para(anda, TranslateTransform.XProperty, ate.X - de.X, 340);
            Anim.Para(anda, TranslateTransform.YProperty, ate.Y - de.Y, 340, 0, AcabarEntrada);

            if (Vista.Child is FrameworkElement vista) EntrarPagina(vista, 1, 40);
            AndarLinha(true, 420);
        }

        private void AcabarEntrada()
        {
            if (Entrada.Visibility != Visibility.Visible) return;
            _entradaPorComecar = false;
            Entrada.Visibility = Visibility.Collapsed;
            MarcaCaixa.Opacity = 1;
        }

        /// <summary>Clique ou tecla: já não se vê a animação. Se os projetos ainda estão a ser lidos, salta quando estiverem prontos.</summary>
        private void SaltarEntrada()
        {
            _entradaSaltada = true;
            if (_entradaPorComecar) return;
            AcabarEntrada();
            _linha?.Andar(false); // (no fim normal não: o autocarro ainda vai a caminho)
        }

        private void Entrada_MouseDown(object sender, MouseButtonEventArgs e) => SaltarEntrada();
    }
}

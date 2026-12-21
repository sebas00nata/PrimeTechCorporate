using System;
using System.Windows;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// O ecrã de carregamento: uma imagem parada (arranque/*.png) que o Windows mostra logo, enquanto o Hub se prepara.
    /// Fica por cima até haver alguma coisa para ver na janela.
    /// </summary>
    internal static class Arranque
    {
        private static SplashScreen _imagem;

        public static void Mostrar()
        {
            // Os testes automáticos abrem atrás das outras janelas: sem imagem (a não ser para medir o arranque).
            if (Environment.GetEnvironmentVariable("PRIMETECH_HUB_SEGUNDO_PLANO") == "1" && !Medidor.Ligado) return;
            try
            {
                double escala;
                using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) escala = g.DpiX / 96.0;
                // A imagem mostra-se ponto por ponto: escolhe-se a do tamanho certo para a escala do ecrã.
                var tamanho = escala >= 1.75 ? "200" : escala >= 1.4 ? "150" : escala >= 1.15 ? "125" : "100";
                _imagem = new SplashScreen(typeof(Arranque).Assembly, "arranque/arranque-" + tamanho + ".png");
                _imagem.Show(false, true);
                Medidor.Marca("ecra_carregamento");
            }
            catch (Exception) { _imagem = null; } // sem imagem, o Hub abre na mesma
        }

        /// <summary>Tira o ecrã de carregamento (pode chamar-se mais do que uma vez).</summary>
        public static void Fechar()
        {
            var i = _imagem;
            if (i == null) return;
            _imagem = null;
            i.Close(TimeSpan.FromMilliseconds(Anim.Ligadas ? 180 : 0));
        }
    }
}

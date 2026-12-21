using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PrimeTechHub.Ui;
using Xunit;

namespace PrimeTechHub.Tests
{
    /// <summary>As peças de Ui/Anim.cs a correr de verdade (sem janela). Só têm sentido com as animações do Windows ligadas.</summary>
    public class AnimTests
    {
        private static void NumaJanela(Action a)
        {
            Exception erro = null;
            var t = new Thread(() =>
            {
                EventHandler imagem = (s, e) => { };
                CompositionTarget.Rendering += imagem; // mantém o relógio das animações a andar
                try { a(); } catch (Exception e) { erro = e; }
                CompositionTarget.Rendering -= imagem;
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (erro != null) ExceptionDispatchInfo.Capture(erro).Throw();
        }

        private static void Esperar(int ms)
        {
            var f = new DispatcherFrame();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (s, e) => { t.Stop(); f.Continue = false; };
            t.Start();
            Dispatcher.PushFrame(f);
        }

        private static void EsperarPor(Func<bool> condicao, string oQue)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (!condicao())
            {
                Assert.True(sw.ElapsedMilliseconds < 5000, "não aconteceu: " + oQue);
                Esperar(10);
            }
        }

        /// <summary>Uma janela do Windows que nunca se mostra: chega para o WPF desenhar e animar.</summary>
        private static T Mostrar<T>(T el) where T : FrameworkElement
        {
            var fonte = new HwndSource(new HwndSourceParameters("teste", 200, 400) { WindowStyle = 0 }) { RootVisual = el };
            GC.KeepAlive(fonte);
            el.UpdateLayout();
            return el;
        }

        private static ScrollViewer Pagina() => Mostrar(new ScrollViewer { Content = new Border { Height = 4000, Width = 100 }, Width = 200, Height = 400 });

        [Fact]
        public void Rolar_MexerNaRodaNaoSaltaParaOTopo() => NumaJanela(() =>
        {
            if (!Anim.Ligadas) return;
            var s = Pagina();
            Anim.Rolar(s, 1500, 600);
            EsperarPor(() => s.VerticalOffset > 100, "rolar");
            double antes = s.VerticalOffset;
            Assert.True(antes < 1500, "acabou depressa demais para o teste");
            s.RaiseEvent(new MouseWheelEventArgs(InputManager.Current.PrimaryMouseDevice, 0, 0) { RoutedEvent = UIElement.PreviewMouseWheelEvent });
            s.UpdateLayout();
            Assert.InRange(s.VerticalOffset, antes - 5, 1500);
        });

        [Fact]
        public void Rolar_ParaQuandoSeMudaDePagina() => NumaJanela(() =>
        {
            if (!Anim.Ligadas) return;
            var s = Pagina();
            Anim.Rolar(s, 1500, 600);
            EsperarPor(() => s.VerticalOffset > 100, "rolar");
            Anim.PararRolar(s);
            s.ScrollToVerticalOffset(0);
            Esperar(800);
            s.UpdateLayout();
            Assert.Equal(0, s.VerticalOffset);
        });

        [Fact]
        public void Entrar_NaoVoltaAAparecerDepoisDeSair() => NumaJanela(() =>
        {
            if (!Anim.Ligadas) return;
            var b = Mostrar(new Border { Width = 50, Height = 50 });
            Anim.Entrar(b, 0, 16, 400);
            EsperarPor(() => b.Opacity > 0.1, "entrar");
            Anim.Sair(b, 0, 8, 800, () => { });
            double anterior = b.Opacity;
            for (int i = 0; i < 30; i++)
            {
                Esperar(20);
                Assert.True(b.Opacity <= anterior + 0.001, "voltou a aparecer: " + anterior + " > " + b.Opacity);
                anterior = b.Opacity;
            }
        });
    }
}

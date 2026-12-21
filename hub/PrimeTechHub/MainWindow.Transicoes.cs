using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// Como se passa de uma vista para outra. O Hub é desenhado por software: mexem-se peças (cartões, blocos), nunca a página toda
    /// de uma vez, que custa o dobro por imagem. Tudo acaba no estado normal, por isso interromper uma animação não deixa restos.
    /// </summary>
    public partial class MainWindow
    {
        private const int MaxBlocos = 10, EntreBlocos = 30, DuracaoEntrada = 260;

        /// <summary>Até quando dura a entrada da vista atual.</summary>
        private DateTime _entradaAte;
        private DispatcherTimer _redesenhoPendente;

        // O cartão de cada projeto que está à vista e a faixa da ficha aberta: as duas pontas do "crescer".
        private readonly Dictionary<Project, FrameworkElement> _cartoes = new Dictionary<Project, FrameworkElement>();
        private Border _faixaFicha;
        private double _voltarA;
        private Action _acabarVoo;

        /// <summary>Faz entrar os blocos da vista um a seguir ao outro, do lado para onde se foi (1 = de baixo, -1 = de cima).</summary>
        private void EntrarPagina(FrameworkElement vista, int sentido, int atrasoMs = 0, double distancia = 36, FrameworkElement exceto = null)
        {
            if (!Anim.Ligadas) return;
            // Só o que se vê: animar o que está mais abaixo gastava tempo sem ninguém dar por isso.
            Rolagem.UpdateLayout();
            int i = 0;
            foreach (var b in Blocos(vista).Where(b => b != exceto && !LugarDe(b).IsEmpty).ToList())
            {
                Anim.Entrar(b, atrasoMs + Math.Min(i, MaxBlocos) * EntreBlocos, sentido * distancia, DuracaoEntrada);
                i++;
            }
            _entradaAte = DateTime.UtcNow.AddMilliseconds(atrasoMs + Math.Min(i, MaxBlocos) * EntreBlocos + DuracaoEntrada + 40);
        }

        /// <summary>Os blocos de uma vista: cada filho, cada cartão das grelhas e cada lado de uma vista em duas partes (Tag "blocos").</summary>
        private static IEnumerable<FrameworkElement> Blocos(FrameworkElement vista)
        {
            if (!(vista is Panel raiz)) return new[] { vista };
            return raiz.Children.OfType<FrameworkElement>().SelectMany(f =>
                f is UniformGrid g ? g.Children.OfType<FrameworkElement>()
                : f is Grid lados && lados.Tag as string == "blocos" ? lados.Children.OfType<FrameworkElement>()
                : f is StackPanel sp && sp.Children.OfType<UniformGrid>().Any() ? Blocos(sp)
                : new[] { f });
        }

        /// <summary>
        /// Para o que chega de fora (conta, equipa, programas instalados): se a vista ainda está a entrar, espera que acabe,
        /// para a página não saltar a meio.
        /// </summary>
        private void RedesenharComCalma()
        {
            _redesenhoPendente?.Stop();
            _redesenhoPendente = null;
            var falta = _entradaAte - DateTime.UtcNow;
            if (falta <= TimeSpan.Zero) { RedesenharMantendoPosicao(); return; }
            var t = new DispatcherTimer { Interval = falta };
            t.Tick += (s, e) => RedesenharComCalma();
            _redesenhoPendente = t;
            t.Start();
        }

        /// <summary>
        /// Volta a desenhar a vista atual sem a fazer saltar para o topo e sem tirar o teclado de onde estava.
        /// No quadro das tarefas, cada cartão desliza de onde estava até onde ficou.
        /// </summary>
        private void RedesenharMantendoPosicao(bool paraOTopo = false)
        {
            double y = paraOTopo ? 0 : Rolagem.VerticalOffset;
            var foco = Keyboard.FocusedElement as FrameworkElement;
            bool haviaFoco = foco != null && Vista.IsAncestorOf(foco);
            string chave = haviaFoco ? Chave(foco) : _focoLembrado.Chave, nome = haviaFoco ? AutomationProperties.GetName(foco) : _focoLembrado.Nome;
            _focoLembrado = default;
            var antes = LugaresDasTarefas();
            Mostrar(animar: false);
            LevarTarefas(antes);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                Rolagem.ScrollToVerticalOffset(y);
                if ((chave == null && nome == null) || _painelAberto || !IsActive || Vista.IsKeyboardFocusWithin) return;
                Procurar(chave, nome)?.Focus();
            }), DispatcherPriority.Loaded);
        }

        private (string Chave, string Nome) _focoLembrado;

        /// <summary>Antes de desligar um botão enquanto o servidor responde: desligado, perde o teclado, e o redesenho seguinte já não sabia onde ele estava.</summary>
        private void LembrarFoco(FrameworkElement el) =>
            _focoLembrado = el.IsKeyboardFocusWithin ? (Chave(el), AutomationProperties.GetName(el)) : default;

        /// <summary>Marca um elemento que se repete na página (uma tarefa, um dia), para o teclado voltar ao mesmo depois de um redesenho.</summary>
        private static T ComChave<T>(T el, string chave) where T : FrameworkElement
        {
            AutomationProperties.SetAutomationId(el, chave);
            return el;
        }

        private static string Chave(FrameworkElement el) => AutomationProperties.GetAutomationId(el);

        /// <summary>O elemento da vista atual que corresponde a outro que lá esteve (ver Navegacao.Foco).</summary>
        private FrameworkElement Procurar(string chave, string nome)
        {
            var todos = new List<FrameworkElement>();
            void Juntar(DependencyObject o)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
                {
                    var f = VisualTreeHelper.GetChild(o, i);
                    if (f is FrameworkElement el && el.Focusable && el.IsEnabled && el.IsVisible) todos.Add(el);
                    Juntar(f);
                }
            }
            Juntar(Vista);
            int qual = Navegacao.Foco(todos.Select(el => (Chave(el), AutomationProperties.GetName(el))).ToList(), chave, nome);
            return qual < 0 ? null : todos[qual];
        }

        // ---------- Do cartão para a ficha, e de volta ----------

        private static bool PeloTeclado => InputManager.Current.MostRecentInputDevice is KeyboardDevice;

        private void AbrirFicha(Project p, FrameworkElement origem = null)
        {
            var de = origem != null ? LugarDe(origem) : Rect.Empty;
            _voltarA = _aProcurar ? 0 : Rolagem.VerticalOffset; // da procura volta-se à lista, do princípio
            _ficha = p;
            _aProcurar = false;
            if (Procura.Text.Length > 0) Procura.Text = "";
            bool cresce = Anim.Ligadas && !de.IsEmpty;
            Mostrar(animar: !cresce);
            if (cresce && _faixaFicha != null)
            {
                Rolagem.UpdateLayout();
                EntrarPagina((FrameworkElement)Vista.Child, 1, 150, 24, _faixaFicha);
                Voar(de, _faixaFicha, 360);
            }
            // Quem anda com o teclado continua do princípio da ficha.
            if (PeloTeclado && IsActive) Dispatcher.BeginInvoke(new Action(() => (Vista.Child as FrameworkElement)?.MoveFocus(new TraversalRequest(FocusNavigationDirection.First))), DispatcherPriority.Loaded);
        }

        private void FecharFicha()
        {
            var p = _ficha;
            var de = _faixaFicha != null && Anim.Ligadas ? LugarDe(_faixaFicha) : Rect.Empty;
            bool teclado = PeloTeclado && IsActive;
            _ficha = null;
            Mostrar(animar: de.IsEmpty, sentido: -1);
            Rolagem.UpdateLayout();
            Rolagem.ScrollToVerticalOffset(_voltarA);
            Rolagem.UpdateLayout();
            _cartoes.TryGetValue(p, out var cartao);
            if (!de.IsEmpty)
            {
                EntrarPagina((FrameworkElement)Vista.Child, -1, 60, 12, cartao);
                if (cartao != null) Voar(de, cartao, 240);
            }
            if (teclado) cartao?.Focus();
        }

        /// <summary>O retângulo de um elemento na zona do conteúdo (vazio se não se vê).</summary>
        private Rect LugarDe(FrameworkElement el)
        {
            if (!el.IsVisible || !Rolagem.IsAncestorOf(el)) return Rect.Empty;
            var r = el.TransformToAncestor(Rolagem).TransformBounds(new Rect(el.RenderSize));
            return r.IntersectsWith(new Rect(Rolagem.RenderSize)) ? r : Rect.Empty;
        }

        /// <summary>
        /// Uma placa vazia anda e muda de tamanho desde <paramref name="de"/> até ao lugar de <paramref name="destino"/>,
        /// que só aparece no fim. Mexe-se um retângulo e não a página: é o que o torna leve.
        /// </summary>
        private void Voar(Rect de, FrameworkElement destino, int ms)
        {
            var ate = LugarDe(destino);
            if (ate.IsEmpty) return;
            var placa = new Border
            {
                Width = de.Width, Height = de.Height,
                Background = destino == _faixaFicha ? FaixaMarca() : Res("Cartao"),
                BorderBrush = Res("LinhaForte"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(destino == _faixaFicha ? 16 : 12),
            };
            Canvas.SetLeft(placa, de.X);
            Canvas.SetTop(placa, de.Y);
            Voo.Children.Add(placa);
            // A crescer, a placa passa por trás e o conteúdo da faixa aparece já por cima dela; a encolher, passa por cima dos outros cartões.
            var faixa = destino == _faixaFicha ? _faixaFicha : null;
            Panel.SetZIndex(Voo, faixa != null ? 0 : 1);
            Brush fundo = faixa?.Background, contorno = faixa?.BorderBrush;
            if (faixa != null)
            {
                faixa.Background = null;
                faixa.BorderBrush = Brushes.Transparent;
                Anim.Entrar(faixa.Child, 150, 10, 220);
            }
            else destino.Opacity = 0;

            bool acabou = false;
            void Acabar()
            {
                if (acabou) return;
                acabou = true;
                _acabarVoo = null;
                Voo.Children.Remove(placa);
                if (faixa != null) { faixa.Background = fundo; faixa.BorderBrush = contorno; }
                else { destino.BeginAnimation(OpacityProperty, null); destino.Opacity = 1; }
            }
            _acabarVoo = Acabar;
            Anim.Para(placa, Canvas.LeftProperty, ate.X, ms);
            Anim.Para(placa, Canvas.TopProperty, ate.Y, ms);
            Anim.Para(placa, WidthProperty, ate.Width, ms);
            Anim.Para(placa, HeightProperty, ate.Height, ms, 0, () =>
            {
                if (acabou || faixa != null) { Acabar(); return; }
                // De volta ao cartão: o que ele tem dentro aparece por cima da placa, sem salto.
                Panel.SetZIndex(Voo, 0);
                Anim.Para(destino, OpacityProperty, 1, 140, 0, Acabar);
            });
            _entradaAte = DateTime.UtcNow.AddMilliseconds(Math.Max(ms + 200, (_entradaAte - DateTime.UtcNow).TotalMilliseconds));
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// A página "A minha conta" (só com conta CEO): quem sou, o que é meu na equipa (tarefas e semana)
    /// e o que fica guardado neste PC (a pasta dos documentos privados, a ligação, sair).
    /// </summary>
    public partial class MainWindow
    {
        private const string Conta = "conta";

        private void AbrirMinhaConta()
        {
            if (LeitorAberto) CloseDoc();
            // Nenhum item da barra lateral fica escolhido: a conta está em baixo, no botão com as iniciais.
            foreach (var rb in Separadores.Children.OfType<RadioButton>()) rb.IsChecked = false;
            _separador = Conta;
            _ficha = null;
            if (_aProcurar || Procura.Text.Length > 0) { _aProcurar = false; Procura.Text = ""; }
            MarcarConta();
            Mostrar();
            if (_conta == EstadoConta.ComConta) _ = LerEquipaAsync();
        }

        /// <summary>O traço azul da barra lateral some na página da conta, e o botão da conta fica realçado.</summary>
        private void MarcarConta()
        {
            bool naConta = _separador == Conta;
            Anim.Para(Traco, OpacityProperty, naConta ? 0 : 1, 150);
            // Fora da conta, larga os valores postos aqui: o botão volta a ter a cor discreta e o efeito do rato do seu estilo.
            if (naConta)
            {
                ContaBotao.Background = Res("DestaqueFundo");
                ContaTexto.Foreground = Brushes.White;
                ContaTexto.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                ContaBotao.ClearValue(BackgroundProperty);
                ContaTexto.ClearValue(TextBlock.ForegroundProperty);
                ContaTexto.ClearValue(TextBlock.FontWeightProperty);
            }
        }

        private FrameworkElement VistaConta()
        {
            var root = new StackPanel();
            var agora = DateTime.UtcNow;
            var eu = _quem?.UserId ?? Guid.Empty;
            var minhas = Calendario.MinhasTarefas(Dados.Tarefas, eu);
            var semana = Calendario.MinhaSemana(Dados.Eventos, eu, agora);
            int atrasadas = minhas.Count(t => Calendario.Atrasada(t, agora));

            root.Children.Add(HeroiConta());

            // Três números que contam ao aparecer.
            var numeros = new UniformGrid { Columns = Colunas(260) >= 3 ? 3 : 1, Margin = new Thickness(-8, 22, -8, 0) };
            numeros.Children.Add(Numero(minhas.Count, minhas.Count == 1 ? "tarefa minha por acabar" : "tarefas minhas por acabar", "\uE9D5", null, () => IrParaEquipa("tarefas")));
            numeros.Children.Add(Numero(atrasadas, atrasadas == 1 ? "atrasada" : "atrasadas", "\uE7BA", atrasadas > 0 ? "Aviso" : null, () => IrParaEquipa("tarefas")));
            numeros.Children.Add(Numero(semana.Count, semana.Count == 1 ? "marcação minha esta semana" : "marcações minhas esta semana", "\uE787", null, () => IrParaEquipa("calendario")));
            root.Children.Add(numeros);
            if (_animarNumeros) for (int i = 0; i < numeros.Children.Count; i++) Anim.Entrar(numeros.Children[i], 60 + i * 50, 8, 220);

            // As minhas tarefas · A minha semana
            var duas = new Grid { Margin = new Thickness(0, 0, 0, 0) };
            bool lado = Colunas(520) >= 2;
            duas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            if (lado)
            {
                duas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
                duas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }
            else
            {
                duas.RowDefinitions.Add(new RowDefinition());
                duas.RowDefinitions.Add(new RowDefinition());
            }

            var colTarefas = new StackPanel();
            colTarefas.Children.Add(TituloSecao("As minhas tarefas", minhas.Count > 6 ? "as 6 mais urgentes" : null));
            if (minhas.Count == 0) colTarefas.Children.Add(Vazio("Nada por acabar em teu nome. Bom trabalho!"));
            foreach (var t in minhas.Take(6)) colTarefas.Children.Add(CartaoTarefa(t));
            colTarefas.Children.Add(Ligacao("Ver o quadro das tarefas", () => IrParaEquipa("tarefas")));
            duas.Children.Add(colTarefas);

            var colSemana = new StackPanel();
            colSemana.Children.Add(TituloSecao("A minha semana", "onde estou ou que marquei"));
            if (semana.Count == 0) colSemana.Children.Add(Vazio("Nada marcado para ti nos próximos 7 dias."));
            foreach (var ev in semana.Take(6)) colSemana.Children.Add(CartaoEvento(ev, comDia: true));
            colSemana.Children.Add(Ligacao("Abrir o calendário", () => IrParaEquipa("calendario")));
            if (lado) Grid.SetColumn(colSemana, 2); else Grid.SetRow(colSemana, 1);
            duas.Children.Add(colSemana);
            root.Children.Add(duas);

            root.Children.Add(TituloSecao("Neste PC", "o que fica guardado aqui, e só aqui"));
            root.Children.Add(BlocoNestePc());
            return root;
        }

        /// <summary>A faixa de cima: as iniciais num círculo com o gradiente da marca, o nome, o email e as etiquetas.</summary>
        private FrameworkElement HeroiConta()
        {
            var nome = _quem?.Nome ?? "";
            var faixa = new Border
            {
                Background = FaixaMarca(),
                BorderBrush = Res("LinhaForte"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(34, 30, 34, 30),
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var circulo = new Grid { Width = 92, Height = 92, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 28, 0) };
            circulo.Children.Add(new System.Windows.Shapes.Ellipse { Fill = GradienteMarca() });
            circulo.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)), StrokeThickness = 1.5 });
            circulo.Children.Add(new TextBlock
            {
                Text = new Membro { Nome = nome }.Iniciais,
                FontSize = 32,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            });
            g.Children.Add(circulo);

            var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textos.Children.Add(Etiqueta("A minha conta"));
            var t = Texto(string.IsNullOrEmpty(nome) ? "Conta" : nome, 32, "Texto", FontWeights.SemiBold, true);
            t.Foreground = Brushes.White;
            t.Margin = new Thickness(0, 4, 0, 0);
            textos.Children.Add(t);
            if (!string.IsNullOrEmpty(_quem?.Email))
            {
                var mail = Texto(_quem.Email, 15, "TextoSuave");
                mail.Margin = new Thickness(0, 2, 0, 0);
                textos.Children.Add(mail);
            }
            var etiquetas = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
            etiquetas.Children.Add(Pilula("CEO", "\uE734", true));
            etiquetas.Children.Add(Pilula("PrimeTech Corporate", "\uE821", false));
            etiquetas.Children.Add(_conta == EstadoConta.SemInternet
                ? Pilula("Sem internet", "\uF384", false, "Amarelo")
                : Pilula("Ligado", "\uE73E", false, "Verde"));
            textos.Children.Add(etiquetas);
            Grid.SetColumn(textos, 1);
            g.Children.Add(textos);
            faixa.Child = g;
            return faixa;
        }

        private FrameworkElement Pilula(string texto, string glifo, bool forte, string corPonto = null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            if (corPonto != null)
                sp.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Res(corPonto), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            else
                sp.Children.Add(new TextBlock { Text = glifo, FontFamily = (FontFamily)FindResource("Icones"), FontSize = 12, Foreground = forte ? Brushes.White : Res("Destaque"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            var tt = Texto(texto, 13, forte ? "Texto" : "TextoSuave", forte ? FontWeights.SemiBold : FontWeights.Normal);
            if (forte) tt.Foreground = Brushes.White;
            tt.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(tt);
            return new Border
            {
                Background = forte ? GradienteMarca() : new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)),
                BorderBrush = forte ? Brushes.Transparent : Res("LinhaForte"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(13),
                Padding = new Thickness(12, 5, 14, 5),
                Margin = new Thickness(0, 0, 8, 6),
                Child = sp,
            };
        }

        private FrameworkElement Numero(int n, string rotulo, string glifo, string cor, Action abrir)
        {
            var sp = new StackPanel();
            var q = QuadradoIcone(glifo, 40, 18);
            q.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(q);
            var num = Texto("0", 40, "Texto", FontWeights.SemiBold, true);
            num.Foreground = cor != null ? Res(cor) : Brushes.White;
            num.Margin = new Thickness(0, 14, 0, 0);
            sp.Children.Add(num);
            var r = Texto(rotulo, 15, "TextoSuave");
            sp.Children.Add(r);
            num.Text = n.ToString();
            if (_animarNumeros) Anim.Contar(num, n);
            var c = CartaoInterativo(sp, abrir, n + " " + rotulo, 20);
            c.Margin = new Thickness(8);
            return c;
        }

        private TextBlock Vazio(string texto)
        {
            var t = Texto(texto, 15, "TextoSuave");
            t.Margin = new Thickness(2, 0, 0, 4);
            return t;
        }

        private FrameworkElement Ligacao(string texto, Action acao)
        {
            var b = BotaoIconeTexto("\uE72A", texto, () => { acao(); return System.Threading.Tasks.Task.CompletedTask; });
            b.HorizontalAlignment = HorizontalAlignment.Left;
            b.Margin = new Thickness(-6, 12, 0, 0);
            return b;
        }

        /// <summary>A pasta dos documentos privados, a ligação à conta e sair.</summary>
        private FrameworkElement BlocoNestePc()
        {
            var caixa = new Border
            {
                Background = Res("Cartao"),
                BorderBrush = Res("Linha"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(26, 8, 26, 8),
            };
            var sp = new StackPanel();

            var pasta = PastaPrivadaAtual;
            bool teste = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PRIMETECH_HUB_PASTA_PRIVADA"));
            string textoPasta = string.IsNullOrEmpty(pasta) ? "Ainda não escolhida. Os documentos de negócio aparecem na página Empresa depois de a escolheres."
                : Directory.Exists(pasta) ? pasta
                : pasta + " (não se encontra: foi mudada de sítio?)";
            var botoesPasta = string.IsNullOrEmpty(pasta)
                ? new[] { Botao("Escolher a pasta", true, EscolherPastaPrivada) }
                : teste ? new Button[0]
                : new[] { Botao("Mudar", false, EscolherPastaPrivada), Botao("Esquecer", false, EsquecerPastaPrivada) };
            sp.Children.Add(LinhaPc("\uE8B7", "Documentos privados", textoPasta, botoesPasta));

            sp.Children.Add(new Border { Height = 1, Background = Res("Linha") });
            string ligacao = _conta == EstadoConta.SemInternet
                ? "Sem internet. Estás a ver a cópia guardada" + (Dados.LidoEmUtc > DateTime.MinValue ? " das " + Lisboa.DeUtc(Dados.LidoEmUtc).ToString("HH:mm 'de' dd/MM") : "") + "."
                : Dados.LidoEmUtc > DateTime.MinValue ? "Ligado. A equipa foi lida às " + Lisboa.DeUtc(Dados.LidoEmUtc).ToString("HH:mm") + "." : "Ligado.";
            var atualizar = Botao("Atualizar", false, async () => { if (_conta == EstadoConta.SemInternet) await LigarAsync(); else await LerEquipaAsync(); });
            sp.Children.Add(LinhaPc("\uE895", "Ligação à equipa", ligacao, atualizar));

            sp.Children.Add(new Border { Height = 1, Background = Res("Linha") });
            var sair = Botao("Sair da conta", false, () =>
            {
                // Sai logo neste PC; o aviso ao servidor (só desta sessão) segue em segundo plano, mesmo sem internet.
                var cliente = _equipa?.Cliente;
                SairParaSemConta();
                if (cliente != null) _ = cliente.SairAsync();
            });
            sp.Children.Add(LinhaPc("\uE72E", "Sessão guardada", "Fica cifrada só para a tua conta do Windows. Sair apaga-a deste PC, e também a cópia da equipa.", sair));

            caixa.Child = sp;
            return caixa;
        }

        private FrameworkElement LinhaPc(string glifo, string titulo, string texto, params Button[] botoes)
        {
            var g = new Grid { Margin = new Thickness(0, 18, 0, 18) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var q = QuadradoIcone(glifo, 40, 18);
            q.Margin = new Thickness(0, 0, 18, 0);
            q.VerticalAlignment = VerticalAlignment.Top;
            g.Children.Add(q);
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var t = Texto(titulo, 16, "Texto", FontWeights.SemiBold);
            t.Foreground = Brushes.White;
            sp.Children.Add(t);
            var d = Texto(texto, 14, "TextoSuave");
            d.Margin = new Thickness(0, 3, 0, 0);
            d.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(d);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            var bs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0) };
            foreach (var b in botoes) { b.Margin = new Thickness(8, 0, 0, 0); bs.Children.Add(b); }
            Grid.SetColumn(bs, 2);
            g.Children.Add(bs);
            return g;
        }
    }
}

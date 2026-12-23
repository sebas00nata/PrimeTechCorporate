using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// Entrar com a conta do BussTrack (a mesma do site e da app). Só contas CEO ficam com sessão
    /// e veem a área da equipa; as outras são recusadas e nada fica guardado.
    /// </summary>
    public partial class MainWindow
    {
        // A chave pública (publishable), a mesma do site e da app: quem pode ver o quê decide-o o servidor (RLS).
        private const string SupabaseUrl = "https://ztakaiyppqqxpqcdwxmf.supabase.co";
        private const string SupabaseChave = "sb_publishable_4g309pJf8slownoZR-A0RA_WQh51RiM";

        private enum EstadoConta { SemConta, ComConta, SemInternet }

        private EstadoConta _conta = EstadoConta.SemConta;
        private EquipaApi _equipa;
        private EquipaDados _dadosEquipa;
        private SessaoGuardada _quem; // só existe depois de confirmado que é CEO
        private bool _painelFechaFora;
        private bool _aGuardar;   // um pedido do painel está a meio: Esc, Cancelar e clicar fora não o fecham
        private int _leitura;     // conta as leituras: só a mais recente conta (as outras chegaram tarde)

        private SupabaseCliente NovoCliente()
        {
            var c = new SupabaseCliente(SupabaseUrl, SupabaseChave);
            c.SessaoMudou += s => GuardarSessao(c, s);
            return c;
        }

        /// <summary>A sessão renovou-se (grava o refresh token novo) ou acabou (apaga o que estava guardado).</summary>
        private void GuardarSessao(SupabaseCliente c, Sessao s)
        {
            // Só conta o cliente da conta atual: um cliente antigo (ou uma tentativa recusada) não mexe nos ficheiros.
            if (_equipa == null || !ReferenceEquals(_equipa.Cliente, c)) return;
            if (s == null)
            {
                Cofre.Apagar(Cofre.SessaoPath);
                Cofre.Apagar(Cofre.EquipaPath);
                return;
            }
            // Antes de se confirmar que é CEO não se guarda nada.
            if (_quem == null) return;
            _quem.RefreshToken = s.RefreshToken;
            _quem.UserId = s.UserId;
            try { _quem.Guardar(Cofre.SessaoPath); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is CryptographicException) { }
        }

        /// <summary>No arranque: se havia sessão guardada, renova-a e confirma que ainda é CEO.</summary>
        private async Task RestaurarSessaoAsync()
        {
            // Os testes automáticos (segundo plano) nunca usam a sessão guardada: renová-la gastava o token
            // da janela verdadeira que a pessoa tem aberta (o servidor recusa tokens reutilizados).
            if (Environment.GetEnvironmentVariable("PRIMETECH_HUB_SEGUNDO_PLANO") == "1") return;
            var g = SessaoGuardada.Ler(Cofre.SessaoPath);
            if (g == null) return;
            _quem = g;
            var c = NovoCliente();
            c.Sessao = new Sessao { RefreshToken = g.RefreshToken, UserId = g.UserId, Email = g.Email };
            _equipa = new EquipaApi(c);
            await LigarAsync();
        }

        /// <summary>Renova a sessão, confirma o cargo e lê a área da equipa. Sem internet, fica com a cópia guardada.</summary>
        private async Task LigarAsync()
        {
            var api = _equipa;
            if (api == null) return;
            try
            {
                await api.Cliente.RenovarAsync();
                if (_equipa != api) return; // entretanto saiu-se da conta
                bool ceo = await api.EhCeoAsync();
                if (_equipa != api) return;
                if (!ceo)
                {
                    SairParaSemConta();
                    _ = api.Cliente.SairAsync();
                    Mensagem(SupabaseErro.Texto(ErroTipo.SemPermissao), TipoNota.Aviso);
                    return;
                }
                _conta = EstadoConta.ComConta;
                await LerEquipaAsync();
            }
            catch (SupabaseErro e) { if (_equipa == api) TratarErroConta(e); }
            catch (Exception) when (_equipa == api) { FicarSemInternet(); } // resposta inesperada: fica com a cópia guardada
        }

        private void FicarSemInternet()
        {
            _conta = EstadoConta.SemInternet;
            if (_dadosEquipa == null) _dadosEquipa = EquipaCache.Ler(Cofre.EquipaPath);
            AtualizarConta();
        }

        /// <summary>O que fazer com um erro do servidor fora dos formulários.</summary>
        private void TratarErroConta(SupabaseErro e)
        {
            switch (e.Tipo)
            {
                case ErroTipo.SemInternet:
                case ErroTipo.Servidor:
                    FicarSemInternet();
                    break;
                case ErroTipo.SessaoRecusada:
                case ErroTipo.SemPermissao:
                    SairParaSemConta();
                    Mensagem(e.Message, TipoNota.Aviso);
                    break;
                default:
                    Mensagem(e.Message, TipoNota.Aviso);
                    break;
            }
        }

        /// <summary>Lê tudo da equipa e guarda a cópia para quando não houver internet.</summary>
        private async Task LerEquipaAsync()
        {
            var api = _equipa;
            if (api == null) return;
            int vez = ++_leitura;
            try
            {
                var d = await api.LerTudoAsync();
                // Chegou tarde: saiu-se da conta ou já começou uma leitura mais nova (que traz o que se acabou de gravar).
                if (_equipa != api || vez != _leitura) return;
                _dadosEquipa = d;
                _conta = EstadoConta.ComConta;
                try { EquipaCache.Guardar(Cofre.EquipaPath, d); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is CryptographicException) { }
                AtualizarConta();
            }
            catch (SupabaseErro e) { if (_equipa == api && vez == _leitura) TratarErroConta(e); }
        }

        private void SairParaSemConta()
        {
            _aGuardar = false;
            if (_painelAberto) FecharPainel();
            _conta = EstadoConta.SemConta;
            _equipa = null;
            _quem = null;
            _dadosEquipa = null;
            Cofre.Apagar(Cofre.SessaoPath);
            Cofre.Apagar(Cofre.EquipaPath);
            if (VideoAberto) _leitorVideo.Fechar();
            if (_separador == "equipa" || _separador == Conta || _separador == PaginaVideos) IrPara("inicio");
            AtualizarConta();
        }

        /// <summary>Põe o cabeçalho, o separador Equipa e a barra "Sem internet" de acordo com a conta.</summary>
        private void AtualizarConta()
        {
            bool dentro = _conta != EstadoConta.SemConta;
            var nome = _quem?.Nome ?? "";
            ContaTexto.Text = dentro ? (nome.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Conta") : "Entrar";
            ContaIniciais.Text = dentro ? new Membro { Nome = nome }.Iniciais : "";
            ContaCirculo.Visibility = dentro ? Visibility.Visible : Visibility.Collapsed;
            ContaIcone.Visibility = dentro ? Visibility.Collapsed : Visibility.Visible;
            System.Windows.Automation.AutomationProperties.SetName(ContaBotao, dentro ? "Conta: " + nome : "Entrar");
            bool mudou = dentro != (EquipaSeparador.Visibility == Visibility.Visible);
            EquipaSeparador.Visibility = VideosSeparador.Visibility = dentro ? Visibility.Visible : Visibility.Collapsed;

            if (_conta == EstadoConta.SemInternet)
            {
                SemInternetTexto.Text = _dadosEquipa != null && _dadosEquipa.LidoEmUtc > DateTime.MinValue
                    ? "Sem internet: estás a ver o que havia às " + Lisboa.DeUtc(_dadosEquipa.LidoEmUtc).ToString("HH:mm 'de' dd/MM") +
                      ". Para marcar ou mudar, liga a internet."
                    : "Sem internet: ainda não há nada da equipa guardado neste PC. Liga a internet para ver.";
                SemInternetBarra.Visibility = Visibility.Visible;
            }
            else SemInternetBarra.Visibility = Visibility.Collapsed;

            if (_dadosEquipa == null && dentro) _dadosEquipa = new EquipaDados();
            AjustarCabecalho();
            MoverTraco(false);
            // Volta a desenhar o Início ("Esta semana") ou a Equipa, sem mexer na procura nem nas fichas.
            if (!_aProcurar && _ficha == null && (_separador == "inicio" || _separador == "equipa" || _separador == Conta)) RedesenharComCalma();
            // Ao entrar ou sair, os vídeos aparecem ou desaparecem também da procura e das outras páginas que os têm.
            else if (mudou && (_aProcurar || (_ficha == null && Videos.Da(_videosTodos, _separador).Count > 0))) RedesenharComCalma();
        }

        private async void SemInternetTentar_Click(object sender, RoutedEventArgs e) => await LigarAsync();

        // ---------- Botão da conta ----------

        private void Conta_Click(object sender, RoutedEventArgs e)
        {
            // No arranque, a conta guardada ainda se está a ligar (o servidor gratuito pode demorar a acordar).
            if (_conta == EstadoConta.SemConta && _equipa != null) Mensagem("Ainda a ligar à conta guardada neste PC. Espera uns segundos.");
            else if (_conta == EstadoConta.SemConta) AbrirPainelEntrar();
            else AbrirMinhaConta();
        }

        private void AbrirPainelEntrar()
        {
            var sp = new StackPanel();
            var titulo = Texto("Entrar", 28, "Texto", FontWeights.SemiBold, true);
            titulo.Foreground = Brushes.White;
            sp.Children.Add(titulo);
            var frase = Texto("Usa a conta do site ou da app BussTrack. Só as contas CEO têm a área da equipa.", 14, "TextoSuave");
            frase.Margin = new Thickness(0, 8, 0, 22);
            sp.Children.Add(frase);

            var email = new TextBox { Style = (Style)FindResource("CaixaTexto"), Tag = "o.teu@email.pt", TextWrapping = TextWrapping.NoWrap };
            System.Windows.Automation.AutomationProperties.SetName(email, "Email");
            var pass = new PasswordBox { Style = (Style)FindResource("CaixaPasse") };
            System.Windows.Automation.AutomationProperties.SetName(pass, "Palavra-passe");
            sp.Children.Add(Rotulo("Email"));
            sp.Children.Add(email);
            sp.Children.Add(Rotulo("Palavra-passe", 16));
            sp.Children.Add(pass);

            var erro = new LinhaErro(Res("Erro"));
            erro.Margin = new Thickness(0, 14, 0, 0);
            sp.Children.Add(erro);

            var entrar = new Button { Style = (Style)FindResource("BotaoPrincipal"), Content = "Entrar", IsDefault = true };
            var cancelar = new Button { Style = (Style)FindResource("BotaoSecundario"), Content = "Cancelar" };
            sp.Children.Add(Botoes(entrar, cancelar));

            async void Tentar()
            {
                erro.Visibility = Visibility.Collapsed;
                if (string.IsNullOrWhiteSpace(email.Text) || pass.Password.Length == 0)
                {
                    Control falta = string.IsNullOrWhiteSpace(email.Text) ? (Control)email : pass;
                    MostrarErro(erro, "Escreve o email e a palavra-passe.", falta);
                    falta.Focus();
                    return;
                }
                entrar.IsEnabled = cancelar.IsEnabled = false;
                entrar.Content = "A entrar…";
                _aGuardar = true;
                try { await EntrarAsync(email.Text.Trim(), pass.Password); }
                catch (SupabaseErro ex) { MostrarErro(erro, ex.Message); }
                finally
                {
                    _aGuardar = false;
                    pass.Clear();
                    entrar.IsEnabled = cancelar.IsEnabled = true;
                    entrar.Content = "Entrar";
                }
            }
            entrar.Click += (s, e) => Tentar();
            cancelar.Click += (s, e) => FecharPainel();

            AbrirPainel(sp, 460, fechaFora: true);
            if (IsActive) email.Focus(); // (numa janela inativa, pôr o foco trazia-a para a frente)
        }

        /// <summary>Mostra o erro no painel; a <paramref name="caixa"/> com o problema fica marcada até se escrever nela.</summary>
        private void MostrarErro(LinhaErro linha, string texto, Control caixa = null)
        {
            linha.Mostrar(texto);
            if (caixa == null) return;
            Reage.SetErro(caixa, true);
            System.Windows.Automation.AutomationProperties.SetHelpText(caixa, texto);
            void Limpar()
            {
                if (!Reage.GetErro(caixa)) return;
                Reage.SetErro(caixa, false);
                caixa.ClearValue(System.Windows.Automation.AutomationProperties.HelpTextProperty);
                if (linha.Text == texto) linha.Visibility = Visibility.Collapsed;
            }
            if (caixa is TextBox tb) tb.TextChanged += (s, e) => Limpar();
            else if (caixa is PasswordBox pb) pb.PasswordChanged += (s, e) => Limpar();
        }

        /// <summary>Entra; recusa (e não guarda nada) se a conta não for CEO.</summary>
        private async Task EntrarAsync(string email, string palavraPasse)
        {
            var c = NovoCliente();
            var api = new EquipaApi(c);
            await c.EntrarAsync(email, palavraPasse);
            bool ceo;
            string nome;
            try
            {
                ceo = await api.EhCeoAsync();
                nome = ceo ? await api.MeuNomeAsync() : null;
            }
            catch (SupabaseErro)
            {
                await c.SairAsync();
                throw;
            }
            if (!ceo)
            {
                await c.SairAsync();
                throw new SupabaseErro(ErroTipo.SemPermissao);
            }

            _quem = new SessaoGuardada { RefreshToken = c.Sessao.RefreshToken, UserId = c.Sessao.UserId, Nome = nome ?? email, Email = email };
            _equipa = api;
            try { _quem.Guardar(Cofre.SessaoPath); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is CryptographicException) { }
            _conta = EstadoConta.ComConta;
            _aGuardar = false;
            FecharPainel();
            AtualizarConta();
            await LerEquipaAsync();
        }

        // ---------- Painel por cima ----------

        private bool _painelAberto;
        private Action _aoFecharPainel;
        private IInputElement _focoAntesDoPainel;

        /// <summary>Abre o painel. Corre <paramref name="aoFechar"/> quando fechar, seja como for; <paramref name="primeiro"/> recebe o teclado.</summary>
        private void AbrirPainel(UIElement conteudo, double largura = 520, bool fechaFora = false, Action aoFechar = null, UIElement primeiro = null)
        {
            var anterior = _aoFecharPainel;
            _aoFecharPainel = aoFechar;
            anterior?.Invoke(); // um painel por cima de outro: o de trás conta como fechado
            if (!_painelAberto) _focoAntesDoPainel = Keyboard.FocusedElement;
            _painelAberto = true;
            _painelFechaFora = fechaFora;
            PainelCaixa.Width = Math.Min(largura, Math.Max(320, ActualWidth - 80));
            PainelCaixa.Child = new ScrollViewer
            {
                Content = conteudo,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false,
                MaxHeight = Math.Max(300, ActualHeight - 160),
            };
            // O leitor (WebView2) desenha-se por cima de tudo o que é WPF: esconde-se enquanto o painel está aberto.
            if (LeitorAberto) DocHost.Visibility = Visibility.Hidden;
            Sobreposicao.Visibility = Visibility.Visible;
            Sobreposicao.IsHitTestVisible = true;
            // Desliza já opaco: a aparecer aos poucos, um bloco deste tamanho dava imagens mais lentas (66 ms na pior, contra 48).
            PainelGrupo.BeginAnimation(OpacityProperty, null); // a saída anterior deixou-o transparente
            PainelGrupo.Opacity = 1;
            PainelGrupo.RenderTransform = Transform.Identity;
            Anim.Viajar(PainelGrupo, 0, 16, 220);
            // O teclado passa para dentro do painel (o Tab não sai de lá: ver TabNavigation em MainWindow.xaml).
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!_painelAberto || !IsActive || PainelCaixa.IsKeyboardFocusWithin) return;
                if (primeiro == null || !primeiro.Focus()) PainelCaixa.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }), System.Windows.Threading.DispatcherPriority.Input);
        }

        private void FecharPainel()
        {
            if (!_painelAberto) return;
            _painelAberto = false;
            var aoFechar = _aoFecharPainel;
            _aoFecharPainel = null;
            Sobreposicao.IsHitTestVisible = false;
            // O teclado volta ao que estava escolhido antes, se ainda existir na página.
            if (_focoAntesDoPainel is UIElement antes && antes.IsVisible && PresentationSource.FromVisual(antes) != null) antes.Focus();
            // A página pode ter sido redesenhada por baixo do painel: procura o mesmo botão na página nova.
            else if (_focoAntesDoPainel is FrameworkElement velho && Procurar(Chave(velho), System.Windows.Automation.AutomationProperties.GetName(velho)) is FrameworkElement novo) novo.Focus();
            else Focus();
            _focoAntesDoPainel = null;
            Anim.Sair(PainelGrupo, 0, 8, 110, () =>
            {
                if (_painelAberto) return; // entretanto abriu-se outro
                Sobreposicao.Visibility = Visibility.Collapsed;
                PainelCaixa.Child = null;
                DocHost.Visibility = Visibility.Visible;
            });
            aoFechar?.Invoke();
        }

        private void Sobreposicao_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_painelFechaFora && !_aGuardar && ReferenceEquals(e.OriginalSource, Sobreposicao)) FecharPainel();
        }

        /// <summary>Pergunta antes de apagar. "Sim" corre <paramref name="sim"/>.</summary>
        private void Confirmar(string pergunta, string textoSim, Func<Task> sim)
        {
            var sp = new StackPanel();
            var t = Texto(pergunta, 18, "Texto", FontWeights.SemiBold, true);
            t.Foreground = Brushes.White;
            sp.Children.Add(t);
            sp.Children.Add(Texto("Não dá para desfazer.", 14, "TextoSuave"));
            var ok = new Button { Style = (Style)FindResource("BotaoPrincipal"), Content = textoSim };
            var nao = new Button { Style = (Style)FindResource("BotaoSecundario"), Content = "Cancelar" };
            ok.Click += async (s, e) =>
            {
                ok.IsEnabled = nao.IsEnabled = false;
                FecharPainel();
                await sim();
            };
            nao.Click += (s, e) => FecharPainel();
            sp.Children.Add(Botoes(ok, nao));
            AbrirPainel(sp, 440, fechaFora: true, primeiro: nao);
        }

        // ---------- Peças dos painéis ----------

        private TextBlock Rotulo(string t, double cima = 0)
        {
            var r = Texto(t, 13, "TextoSuave", FontWeights.SemiBold);
            r.Margin = new Thickness(0, cima, 0, 6);
            return r;
        }

        private static StackPanel Botoes(params Button[] botoes)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 26, 0, 0) };
            foreach (var b in botoes)
            {
                b.Margin = new Thickness(0, 0, 10, 0);
                sp.Children.Add(b);
            }
            return sp;
        }

        private FrameworkElement Iniciais(string nome, double lado = 30, double letra = 12)
        {
            var g = new Grid { Width = lado, Height = lado, VerticalAlignment = VerticalAlignment.Center };
            g.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Res("DestaqueFundo"), Stroke = Res("Destaque"), StrokeThickness = 1 });
            g.Children.Add(new TextBlock
            {
                Text = new Membro { Nome = nome }.Iniciais,
                FontSize = letra,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            });
            if (!string.IsNullOrEmpty(nome)) g.ToolTip = nome;
            return g;
        }

        /// <summary>Em ecrãs estreitos, a procura encolhe e os textos do cabeçalho ficam só ícones.</summary>
        /// <summary>Barra lateral mais estreita em ecrãs pequenos; no ecrã inteiro da apresentação, desaparece.</summary>
        private void AjustarCabecalho()
        {
            // Larguras em unidades do WPF (um ecrã de 1920 a 125 % dá 1536).
            double w = ActualWidth;
            double lateral = _ecraInteiro ? 0 : w >= 1300 ? 264 : 232;
            ColunaLateral.Width = new GridLength(lateral);
            // Na barra do leitor, com pouco espaço ficam só os ícones (o nome aparece ao passar o rato).
            var textos = w - lateral >= 1060 ? Visibility.Visible : Visibility.Collapsed;
            ImprimirTexto.Visibility = textos;
            ForaTexto.Visibility = textos;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// Os vídeos do BussTrack: a página Vídeos, as faixas nas outras páginas (Início, App, Apresentação, Empresa, procura)
    /// e o leitor que abre por cima de tudo. Só com uma conta CEO: sem ela, não há separador, faixas nem resultados na procura. As capas são imagens paradas: nada toca sem se carregar.
    /// </summary>
    public partial class MainWindow
    {
        private const string PaginaVideos = "videos";

        private List<Video> _videosTodos = new List<Video>();
        /// <summary>Os vídeos que quem está a usar o Hub pode ver. Tudo o que os mostra passa por aqui.</summary>
        private List<Video> _videos => Videos.Para(_videosTodos, VeVideos);
        private bool VeVideos => _conta != EstadoConta.SemConta;
        private LeitorVideo _leitorVideo;
        private IInputElement _focoAntesDoVideo;
        private string _chaveAntesDoVideo;

        private bool VideoAberto => _leitorVideo?.Aberto == true;

        private FrameworkElement VistaVideos()
        {
            var root = new StackPanel();
            root.Children.Add(CabecalhoVista(null, "Vídeos", "O BussTrack em menos de um minuto de cada vez. Carrega num para o ver, com som.", "movie"));
            if (_videos.Count == 0)
            {
                root.Children.Add(EstadoVazio("mood-empty", "Esta cópia do projeto não tem os vídeos (pasta hub/videos/busstrack)."));
                return root;
            }
            var destaque = Videos.Destaque(_videos);
            if (destaque != null) root.Children.Add(FaixaDeVideos(new List<Video> { destaque }));
            var g = Grelha(Math.Min(5, Colunas(190)));
            foreach (var v in _videos.Where(v => v != destaque)) g.Children.Add(CartaoVideo(v));
            root.Children.Add(g);
            return root;
        }

        /// <summary>Junta à página os vídeos que lhe dizem respeito; se não houver nenhum, não acrescenta nada.</summary>
        private void JuntarVideos(Panel root, string pagina)
        {
            var videos = Videos.Da(_videos, pagina);
            if (videos.Count == 0) return;
            var titulo = (DockPanel)TituloSecao(videos.Count == 1 ? "Em vídeo" : "Vídeos");
            var todos = new Button { Style = (Style)FindResource("BotaoTexto"), Content = "Ver todos", VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, -8, -11, -6) };
            System.Windows.Automation.AutomationProperties.SetName(todos, "Ver todos os vídeos");
            todos.Click += (s, e) => IrPara(PaginaVideos);
            DockPanel.SetDock(todos, Dock.Right);
            titulo.Children.Insert(0, todos);
            root.Children.Add(titulo);
            root.Children.Add(FaixaDeVideos(videos));
        }

        /// <summary>Os vídeos fora da página deles: a capa ao lado do texto, para ocuparem pouca altura.</summary>
        private FrameworkElement FaixaDeVideos(List<Video> videos)
        {
            var g = Grelha(videos.Count == 1 ? 1 : Colunas(380));
            foreach (var v in videos) g.Children.Add(CartaoVideoDeitado(v, larga: videos.Count == 1 && v.CapaLarga != null));
            return g;
        }

        private FrameworkElement CartaoVideo(Video v)
        {
            var sp = new StackPanel();
            sp.Children.Add(new CapaVideo(v.Capa, 9 / 16.0));
            var nome = Texto(v.Nome, 16, "Texto", FontWeights.SemiBold, true);
            nome.Foreground = Brushes.White;
            nome.Margin = new Thickness(4, 12, 4, 0);
            sp.Children.Add(nome);
            var duracao = Texto(v.Segundos + " s", 13, "TextoSuave");
            duracao.Margin = new Thickness(4, 2, 4, 4);
            sp.Children.Add(duracao);
            return CartaoDeVideo(v, sp);
        }

        private FrameworkElement CartaoVideoDeitado(Video v, bool larga)
        {
            var linha = new DockPanel();
            var capa = larga ? new CapaVideo(v.CapaLarga, 16 / 9.0) { Width = 320 } : new CapaVideo(v.Capa, 9 / 16.0) { Width = 104 };
            DockPanel.SetDock(capa, Dock.Left);
            linha.Children.Add(capa);
            var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 8, 12, 8) };
            var nome = Texto(v.Nome, 18, "Texto", FontWeights.SemiBold, true);
            nome.Foreground = Brushes.White;
            textos.Children.Add(nome);
            var frase = Texto(v.Frase, 14, "TextoSuave");
            frase.Margin = new Thickness(0, 6, 0, 0);
            textos.Children.Add(frase);
            var duracao = Texto(v.Segundos + " s", 13, "TextoSuave");
            duracao.Margin = new Thickness(0, 10, 0, 0);
            textos.Children.Add(duracao);
            linha.Children.Add(textos);
            return CartaoDeVideo(v, linha);
        }

        private Button CartaoDeVideo(Video v, UIElement conteudo) =>
            ComChave(CartaoInterativo(conteudo, () => AbrirVideo(v), "Ver o vídeo «" + v.Nome + "», " + v.Segundos + " segundos", 10), "video-" + v.Id);

        // ---------- O leitor ----------

        private void AbrirVideo(Video v)
        {
            if (_leitorVideo == null) CriarLeitorVideo();
            _focoAntesDoVideo = Keyboard.FocusedElement;
            _chaveAntesDoVideo = _focoAntesDoVideo is FrameworkElement el ? Chave(el) : null;
            _leitorVideo.Abrir(_videos, v);
            // O Hub desenha por software: com a página à vista por trás, voltava a pintá-la em cada imagem do vídeo.
            Lateral.Visibility = Principal.Visibility = Visibility.Hidden;
        }

        private void CriarLeitorVideo()
        {
            _leitorVideo = new LeitorVideo();
            Grid.SetColumnSpan(_leitorVideo, 2);
            var raiz = (Grid)Principal.Parent;
            raiz.Children.Insert(raiz.Children.IndexOf(Notas), _leitorVideo); // as mensagens ficam por cima
            _leitorVideo.AbrirFora += OpenOutside;
            StateChanged += (s, e) => { if (WindowState == WindowState.Minimized) _leitorVideo.Pausar(); };
            _leitorVideo.Fechou += () =>
            {
                Lateral.Visibility = Principal.Visibility = Visibility.Visible;
                // O teclado volta à capa de onde se veio, mesmo que a página se tenha redesenhado entretanto.
                var foco = _focoAntesDoVideo as FrameworkElement;
                _focoAntesDoVideo = null;
                if (!IsActive) return;
                if (foco == null || !foco.IsLoaded) foco = string.IsNullOrEmpty(_chaveAntesDoVideo) ? null : Procurar(_chaveAntesDoVideo, null);
                if (foco != null) foco.Focus(); else Focus();
            };
        }
    }
}

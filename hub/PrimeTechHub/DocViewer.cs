using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using PrimeTechHub.Core;

namespace PrimeTechHub
{
    /// <summary>Mostra documentos (HTML, PDF, Markdown, imagens) dentro do Hub, com o WebView2.</summary>
    internal sealed class DocViewer
    {
        private static bool _loaderSet;
        private readonly Border _host;
        private WebView2 _web;
        private Task _preparing;
        private bool _isMarkdown;
        private int _pedido; // conta os documentos pedidos: só o mais recente se mostra

        /// <summary>O documento mudou por uma ligação (outro .md): título e caminho novos.</summary>
        public event Action<string, string> DocumentoMudou;
        /// <summary>O tamanho da letra mudou (botões ou Ctrl + roda do rato).</summary>
        public event Action<double, bool> ZoomMudou;
        /// <summary>A página pediu ecrã inteiro (a apresentação, tecla F) ou saiu dele.</summary>
        public event Action<bool> EcraInteiroMudou;
        /// <summary>A página enviou uma mensagem ao Hub: endereço da página e texto.</summary>
        public event Action<string, string> MensagemRecebida;

        /// <summary>A pasta do repositório: as ligações dos documentos só abrem ficheiros cá de dentro.</summary>
        public string Raiz { get; set; }

        /// <summary>A pasta dos documentos privados deste PC (ou null): os PDF de lá também abrem no leitor.</summary>
        public string PastaExtra { get; set; }

        public DocViewer(Border host) => _host = host;

        public double Zoom => _web?.ZoomFactor ?? 1.0;

        /// <summary>Prepara o motor em segundo plano, para o primeiro documento abrir depressa.</summary>
        public Task PrepareAsync()
        {
            // Se falhou (por exemplo, faltava o WebView2 e entretanto instalou-se), tenta outra vez.
            if (_preparing == null || _preparing.IsFaulted || _preparing.IsCanceled) _preparing = CreateAsync();
            return _preparing;
        }

        /// <param name="esconder">Só mostrar a página quando estiver pronta (até lá vê-se o que está por trás do leitor).</param>
        public async Task ShowAsync(string path, double zoomMarkdown, bool esconder = false)
        {
            int vez = ++_pedido;
            if (esconder) _host.Visibility = System.Windows.Visibility.Hidden;
            try
            {
                await PrepareAsync();
                if (vez != _pedido) return; // entretanto fechou-se ou abriu-se outro
                _isMarkdown = Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase);
                var ficheiro = _isMarkdown ? await Task.Run(() => MarkdownFile(path)) : path;
                if (vez != _pedido) return;
                _web.ZoomFactor = _isMarkdown ? zoomMarkdown : 1.0;
                var pronta = esconder ? PaginaPronta() : null;
                _web.CoreWebView2.Navigate(new Uri(ficheiro).AbsoluteUri);
                // Uma página muito pesada mostra-se ao fim de 8 s, mesmo incompleta.
                if (pronta != null) await Task.WhenAny(pronta, Task.Delay(8000));
            }
            finally
            {
                if (vez == _pedido) _host.Visibility = System.Windows.Visibility.Visible;
            }
            if (vez == _pedido) _web.Focus();
        }

        /// <summary>Acaba quando a próxima página (sem contar a vazia) tiver o texto no sítio, ou não se conseguir abrir.</summary>
        private Task PaginaPronta()
        {
            var core = _web.CoreWebView2;
            var fim = new TaskCompletionSource<bool>();
            void Acabou()
            {
                if (core.Source == "about:blank") return;
                core.DOMContentLoaded -= AoLer;
                core.NavigationCompleted -= AoCompletar;
                fim.TrySetResult(true);
            }
            void AoLer(object s, CoreWebView2DOMContentLoadedEventArgs e) => Acabou();
            void AoCompletar(object s, CoreWebView2NavigationCompletedEventArgs e) => Acabou();
            core.DOMContentLoaded += AoLer;
            core.NavigationCompleted += AoCompletar; // PDF e imagens
            return fim.Task;
        }

        public void SetZoom(double z)
        {
            if (_web != null) _web.ZoomFactor = z;
        }

        public async Task PrintAsync()
        {
            if (_web?.CoreWebView2 != null) await _web.CoreWebView2.ExecuteScriptAsync("window.print()");
        }

        /// <summary>Envia uma mensagem (JSON) à página aberta.</summary>
        public void EnviarMensagem(string json) => _web?.CoreWebView2?.PostWebMessageAsJson(json);

        public async void SairEcraInteiro()
        {
            try
            {
                if (_web?.CoreWebView2 != null)
                    await _web.CoreWebView2.ExecuteScriptAsync("document.fullscreenElement && document.exitFullscreen()");
            }
            catch (Exception) { /* a página já tinha saído */ }
        }

        /// <summary>Para vídeos/sons e liberta a página ao voltar à lista.</summary>
        public void Clear()
        {
            _pedido++;
            if (_web?.CoreWebView2 != null) _web.CoreWebView2.Navigate("about:blank");
        }

        /// <summary>
        /// O Markdown vira uma página HTML num ficheiro temporário, com &lt;base&gt; na pasta do documento:
        /// assim as imagens e as ligações relativas (outros .md, pastas) funcionam como no GitHub.
        /// </summary>
        private static string LeitorFolder => Path.Combine(EmbeddedAssemblies.DataFolder, "leitor");

        private static string MarkdownFile(string path)
        {
            var folder = LeitorFolder;
            Directory.CreateDirectory(folder);
            string name;
            using (var sha = SHA1.Create())
                name = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToLowerInvariant())).Take(8).Select(b => b.ToString("x2"))) + ".html";
            var file = Path.Combine(folder, name);
            var baseHref = new Uri(Path.GetDirectoryName(path).TrimEnd('\\') + "\\").AbsoluteUri;
            File.WriteAllText(file, Markdown.Page(Titulo(path), File.ReadAllText(path), baseHref), new UTF8Encoding(false));
            return file;
        }

        /// <summary>Título para a barra: o primeiro "# Título" do Markdown, ou o nome do ficheiro.</summary>
        public static string Titulo(string path)
        {
            try
            {
                foreach (var l in File.ReadLines(path).Take(40))
                    if (l.StartsWith("# ")) return l.Substring(2).Trim();
            }
            catch (IOException) { }
            return Path.GetFileNameWithoutExtension(path);
        }

        private async Task CreateAsync()
        {
            if (!_loaderSet)
            {
                CoreWebView2Environment.SetLoaderDllFolderPath(EmbeddedAssemblies.ExtractLoader());
                _loaderSet = true;
            }

            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(EmbeddedAssemblies.DataFolder, "WebView2"));
            var web = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.FromArgb(11, 18, 32) };
            _host.Child = web;
            try { await web.EnsureCoreWebView2Async(env); }
            catch
            {
                _host.Child = null;
                web.Dispose();
                throw;
            }

            var core = web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = true;
            await core.AddScriptToExecuteOnDocumentCreatedAsync(CursorScript);

            // Ligações para fora (http/https/mailto) abrem no browser do PC; ficheiros locais ficam no Hub.
            core.NewWindowRequested += (s, e) => { e.Handled = true; OpenOutside(e.Uri); };
            core.DownloadStarting += (s, e) => { e.Cancel = true; };
            core.NavigationStarting += (s, e) => OnNavigationStarting(e);
            core.ContainsFullScreenElementChanged += (s, e) => EcraInteiroMudou?.Invoke(core.ContainsFullScreenElement);
            core.WebMessageReceived += (s, e) =>
            {
                string texto;
                try { texto = e.TryGetWebMessageAsString(); }
                catch (ArgumentException) { return; } // não é texto: não é uma mensagem para o Hub
                MensagemRecebida?.Invoke(e.Source, texto);
            };
            web.ZoomFactorChanged += (s, e) => ZoomMudou?.Invoke(web.ZoomFactor, _isMarkdown);
            _web = web;
        }

        private void OnNavigationStarting(CoreWebView2NavigationStartingEventArgs e)
        {
            var uri = e.Uri ?? "";
            if (uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                uri.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            {
                if (e.IsUserInitiated) { e.Cancel = true; OpenOutside(uri); }
                return;
            }
            if (!uri.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) return;

            // Ligação para um ficheiro do computador, carregada numa página.
            string path;
            try
            {
                var u = new Uri(uri);
                // Nunca pastas de rede (\\servidor\…): só ligar a elas já mandava dados do PC para fora.
                if (u.IsUnc || !string.IsNullOrEmpty(u.Host)) { e.Cancel = true; return; }
                path = u.LocalPath;
            }
            catch (UriFormatException) { e.Cancel = true; return; }
            if (!e.IsUserInitiated) return;

            // Só ficheiros do repositório, da pasta privada escolhida neste PC, ou a página do próprio leitor (para as âncoras).
            // (O WebView2 conta como "iniciadas pelo utilizador" também as navegações pedidas pelo Hub.)
            if (!ProjectActions.IsInside(Raiz, path) && !ProjectActions.IsInside(LeitorFolder, path) && !ProjectActions.IsInside(PastaExtra, path)) { e.Cancel = true; return; }

            if (Directory.Exists(path))
            {
                // Uma pasta: mostra o README dela, se tiver (como no GitHub).
                e.Cancel = true;
                var readme = Path.Combine(path, "README.md");
                if (File.Exists(readme)) ShowLinked(readme);
                return;
            }
            if (Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                if (File.Exists(path)) ShowLinked(path);
                return;
            }
            // Só se abrem no Hub os tipos que ele sabe mostrar; o resto (programas, scripts…) não.
            if (!ProjectActions.OpensInViewer(path)) e.Cancel = true;
        }

        private async void ShowLinked(string path)
        {
            try
            {
                await ShowAsync(path, _web.ZoomFactor);
                DocumentoMudou?.Invoke(Titulo(path), path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void OpenOutside(string uri)
        {
            try
            {
                if (uri.StartsWith("http", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception) { }
        }

        /// <summary>
        /// O pontinho do site também dentro dos documentos: um cursor de imagem (sem atraso), azul-claro nos fundos
        /// escuros e azul-escuro nos claros; nas caixas de texto fica o cursor de escrever. Páginas que já têm o seu
        /// pontinho (a apresentação, os sites) ficam com o delas.
        /// </summary>
        private const string CursorScript = @"(function () {
  if (window.top !== window) return;
  function svg(c) { return 'url(""data:image/svg+xml,' + encodeURIComponent(""<svg xmlns='http://www.w3.org/2000/svg' width='16' height='16'><circle cx='8' cy='8' r='2.5' fill='"" + c + ""'/></svg>"") + '"") 8 8, auto'; }
  var nao = ':not(.fx-cursor):not(.tem-cursor-ponto)';
  var css = 'html.hub-cursor{--hub-cur:' + svg('#38bdf8') + '}html.hub-cursor.hub-claro{--hub-cur:' + svg('#0369a1') + '}' +
    'html.hub-cursor' + nao + ', html.hub-cursor' + nao + ' *{cursor:var(--hub-cur) !important}' +
    'html.hub-cursor' + nao + ' :is(input:not([type=button]):not([type=submit]):not([type=checkbox]):not([type=radio]):not([type=range]),textarea,[contenteditable=true]){cursor:text !important}';
  function claro(el) {
    for (; el && el.nodeType === 1; el = el.parentElement) {
      var c = getComputedStyle(el).backgroundColor.match(/[\d.]+/g);
      if (!c || (c.length > 3 && +c[3] < 0.5)) continue;
      var l = c.slice(0, 3).map(function (v) { v = v / 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); });
      return 0.2126 * l[0] + 0.7152 * l[1] + 0.0722 * l[2] > 0.3;
    }
    return true;
  }
  function arrancar() {
    var s = document.createElement('style'); s.textContent = css;
    (document.head || document.documentElement).appendChild(s);
    document.documentElement.classList.add('hub-cursor');
  }
  if (document.documentElement) arrancar(); else document.addEventListener('DOMContentLoaded', arrancar);
  document.addEventListener('pointerover', function (e) {
    document.documentElement.classList.toggle('hub-claro', claro(e.target instanceof Element ? e.target : null));
  }, { passive: true });
})();";
    }
}

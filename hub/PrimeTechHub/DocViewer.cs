using System;
using System.Diagnostics;
using System.IO;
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

        public DocViewer(Border host) => _host = host;

        public async Task ShowAsync(string path)
        {
            await EnsureAsync();
            if (Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase))
                _web.CoreWebView2.NavigateToString(Markdown.Page(Path.GetFileName(path), File.ReadAllText(path)));
            else
                _web.CoreWebView2.Navigate(new Uri(path).AbsoluteUri);
            _web.Focus();
        }

        /// <summary>Para vídeos/sons e liberta a página ao voltar à lista.</summary>
        public void Clear()
        {
            if (_web?.CoreWebView2 != null) _web.CoreWebView2.Navigate("about:blank");
        }

        private async Task EnsureAsync()
        {
            if (_web != null) return;

            if (!_loaderSet)
            {
                CoreWebView2Environment.SetLoaderDllFolderPath(EmbeddedAssemblies.ExtractLoader());
                _loaderSet = true;
            }

            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(EmbeddedAssemblies.DataFolder, "WebView2"));
            var web = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.FromArgb(11, 18, 32) };
            _host.Child = web;
            await web.EnsureCoreWebView2Async(env);

            var core = web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            // Ligações para fora (http/https/mailto) abrem no browser do PC; ficheiros locais ficam no Hub.
            core.NewWindowRequested += (s, e) => { e.Handled = true; OpenOutside(e.Uri); };
            core.NavigationStarting += (s, e) =>
            {
                if (e.Uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    e.Uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    e.Uri.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                {
                    if (e.IsUserInitiated) { e.Cancel = true; OpenOutside(e.Uri); }
                }
            };
            _web = web;
        }

        private static void OpenOutside(string uri)
        {
            if (uri.StartsWith("http", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
    }
}

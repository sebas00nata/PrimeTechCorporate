using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace PrimeTechHub.Core
{
    /// <summary>A cópia não se pôde trocar porque está a ser usada; a antiga ficou no sítio.</summary>
    public class CopyInUseException : IOException
    {
        public CopyInUseException(Exception inner)
            : base("A cópia deste PC está a ser usada (feche o VS Code ou o Explorador que a tenham aberta) e ficou como estava.", inner) { }
    }

    /// <summary>
    /// Cópia do repositório para quem não tem um clone (modo Cópia local).
    /// Descarrega o ZIP do GitHub (o repositório é público), por isso não precisa de Git.
    /// </summary>
    public static class LocalCopy
    {
        public static string Parent =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PrimeTech Hub");

        public static string Folder => Path.Combine(Parent, "PrimeTechCorporate");

        private static string StampFile => Path.Combine(Parent, "atualizado.txt");

        public static bool Exists => File.Exists(Path.Combine(Folder, Catalog.RelativePath)) || Directory.Exists(Path.Combine(Folder, "site-empresa"));

        public static DateTime? LastUpdate
        {
            get
            {
                try
                {
                    return File.Exists(StampFile)
                        ? DateTime.Parse(File.ReadAllText(StampFile).Trim(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                        : (DateTime?)null;
                }
                catch (FormatException) { return null; }
            }
        }

        /// <summary>
        /// Põe <paramref name="novo"/> no lugar de <paramref name="destino"/>. A pasta antiga é primeiro renomeada:
        /// se algum ficheiro dela estiver aberto, o Windows recusa e a cópia antiga fica inteira (lança IOException).
        /// Só depois se apaga a antiga (se falhar, fica para a próxima vez).
        /// </summary>
        public static void Replace(string novo, string destino)
        {
            var antiga = destino + ".antiga";
            // Uma .antiga que ficou de uma vez anterior só se apaga se ainda houver cópia; senão é ela a cópia.
            if (Directory.Exists(antiga))
            {
                if (Directory.Exists(destino)) TryDelete(antiga);
                else Directory.Move(antiga, destino);
            }

            bool moved = false;
            try
            {
                if (Directory.Exists(destino)) { Directory.Move(destino, antiga); moved = true; }
                Directory.Move(novo, destino);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Pôr a cópia antiga de volta no sítio.
                if (moved && !Directory.Exists(destino))
                {
                    try { Directory.Move(antiga, destino); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
                throw new CopyInUseException(e);
            }
            TryDelete(antiga);
        }

        private static void TryDelete(string dir)
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>
        /// Copia tudo e vai dizendo quantos bytes já passaram (no máximo 4 vezes por segundo, e no fim).
        /// Se não chegar nada durante <paramref name="limiteParado"/>, desiste com uma IOException.
        /// </summary>
        public static async Task CopiarAsync(Stream origem, Stream destino, Action<long> aoAvancar, TimeSpan limiteParado)
        {
            var buffer = new byte[81920];
            long total = 0;
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                var ler = origem.ReadAsync(buffer, 0, buffer.Length, System.Threading.CancellationToken.None);
                int n;
                using (var cancelar = new System.Threading.CancellationTokenSource())
                {
                    if (await Task.WhenAny(ler, Task.Delay(limiteParado, cancelar.Token)).ConfigureAwait(false) != ler)
                    {
                        // A leitura abandonada ainda pode falhar quando a ligação se fechar: o erro dela já não interessa.
                        _ = ler.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                        throw new IOException("A internet deixou de responder a meio do descarregamento.");
                    }
                    cancelar.Cancel();
                    n = await ler.ConfigureAwait(false);
                }
                if (n == 0) break;
                await destino.WriteAsync(buffer, 0, n).ConfigureAwait(false);
                total += n;
                if (relogio.ElapsedMilliseconds >= 250) { aoAvancar?.Invoke(total); relogio.Restart(); }
            }
            aoAvancar?.Invoke(total);
        }

        /// <summary>Descarrega o ramo e troca a cópia antiga pela nova. Mudanças feitas na cópia antiga perdem-se.</summary>
        public static async Task DownloadAsync(string repositorio, string ramo, IProgress<string> progress)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            Directory.CreateDirectory(Parent);

            var url = "https://codeload.github.com/" + repositorio + "/zip/refs/heads/" + Uri.EscapeDataString(ramo);
            var zip = Path.Combine(Parent, "download.zip");
            var tmp = Path.Combine(Parent, "a-extrair");

            progress?.Report("A descarregar os projetos do GitHub…");
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("PrimeTechHub/1.0");
                using (var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
                {
                    resp.EnsureSuccessStatusCode();
                    using (var origem = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (var fs = File.Create(zip))
                        await CopiarAsync(origem, fs, n => progress?.Report("A descarregar os projetos do GitHub… " +
                            (n / 1048576.0).ToString("0.0", CultureInfo.GetCultureInfo("pt-PT")) + " MB"), TimeSpan.FromSeconds(60)).ConfigureAwait(false);
                }
            }

            progress?.Report("A extrair…");
            await Task.Run(() =>
            {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                ZipFile.ExtractToDirectory(zip, tmp);
                // O ZIP do GitHub tem uma pasta de topo (PrimeTechCorporate-main).
                var inner = Directory.GetDirectories(tmp).Single();
                Replace(inner, Folder);
                Directory.Delete(tmp, true);
                File.Delete(zip);
                File.WriteAllText(StampFile, DateTime.Now.ToString("o", CultureInfo.InvariantCulture));
            }).ConfigureAwait(false);
        }
    }
}

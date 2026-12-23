using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// Mede a fluidez das animações. Só corre em segundo plano (PRIMETECH_HUB_SEGUNDO_PLANO=1) e com
    /// PRIMETECH_HUB_MEDIR_ANIMACOES=ficheiro.csv: passa pelas páginas, grava os tempos por imagem e fecha-se.
    /// Um ecrã de 60 Hz pede 16,7 ms por imagem; "render" é o tempo do processador a desenhar cada uma.
    /// </summary>
    public partial class MainWindow
    {
        [DllImport("kernel32.dll")] private static extern bool QueryThreadCycleTime(IntPtr h, out ulong ciclos);
        [DllImport("kernel32.dll")] private static extern IntPtr OpenThread(uint acesso, bool herda, uint id);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

        private static double _ciclosPorMs;
        private readonly List<string> _medidas = new List<string>();

        private void LigarMedidor()
        {
            var saida = Environment.GetEnvironmentVariable("PRIMETECH_HUB_MEDIR_ANIMACOES");
            if (string.IsNullOrEmpty(saida)) return;
            CalibrarMedidor();
            MedidasViagem = v =>
            {
                var t = v.Tempos.OrderBy(x => x).DefaultIfEmpty(0).ToList();
                _medidas.Add(string.Format(CultureInfo.InvariantCulture, "viagem para {0};{1};0;{2:0.0};{3:0.0};{4:0.0};0;0;0", _separador, t.Count, t.Average(), t[(int)(t.Count * 0.95)], t.Last()));
            };
            _ = Medir("arranque", () => { }, 1600, 0);
            ContentRendered += async (s, e) =>
            {
                await Task.Delay(2500);
                try { await CorrerMedicao(); }
                catch (Exception ex) { _medidas.Add("ERRO;" + ex); }
                File.WriteAllLines(saida, _medidas);
                Close();
            };
        }

        /// <summary>Ciclos de processador gastos por cada linha de execução do Hub.</summary>
        private static Dictionary<uint, ulong> CiclosPorLinha()
        {
            var d = new Dictionary<uint, ulong>();
            foreach (ProcessThread t in Process.GetCurrentProcess().Threads)
            {
                var h = OpenThread(0x0840, false, (uint)t.Id);
                if (h == IntPtr.Zero) continue;
                if (QueryThreadCycleTime(h, out var c)) d[(uint)t.Id] = c;
                CloseHandle(h);
            }
            return d;
        }

        private static void CalibrarMedidor()
        {
            uint eu = GetCurrentThreadId();
            var antes = CiclosPorLinha()[eu];
            var sw = Stopwatch.StartNew();
            double x = 1;
            while (sw.ElapsedMilliseconds < 300) x = Math.Sqrt(x + 1);
            _ciclosPorMs = (CiclosPorLinha()[eu] - antes) / sw.Elapsed.TotalMilliseconds;
        }

        private static double GastoMs(Dictionary<uint, ulong> antes, Dictionary<uint, ulong> depois, uint id) =>
            (depois[id] - (antes.TryGetValue(id, out var v) ? v : 0)) / _ciclosPorMs;

        private async Task Medir(string nome, Action acao, int ms = 500, int pausa = 250)
        {
            // PRIMETECH_HUB_MEDIR_SO=equipa,rolar corre só os cenários com essas palavras (os outros fazem-se sem medir).
            var so = Environment.GetEnvironmentVariable("PRIMETECH_HUB_MEDIR_SO");
            if (!string.IsNullOrEmpty(so) && !so.Split(',').Any(x => nome.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                acao();
                await Task.Delay(50);
                return;
            }
            await Task.Delay(pausa);
            var tempos = new List<double>();
            var ultimo = TimeSpan.MinValue;
            var sw = new Stopwatch();
            double anterior = 0;
            EventHandler imagem = (s, e) =>
            {
                var r = ((RenderingEventArgs)e).RenderingTime;
                if (r == ultimo) return;
                ultimo = r;
                var t = sw.Elapsed.TotalMilliseconds;
                tempos.Add(t - anterior);
                anterior = t;
            };
            var antes = CiclosPorLinha();
            sw.Start();
            CompositionTarget.Rendering += imagem;
            acao();
            double construir = sw.Elapsed.TotalMilliseconds;
            await Task.Delay(ms);
            CompositionTarget.Rendering -= imagem;
            var depois = CiclosPorLinha();
            uint eu = GetCurrentThreadId();
            double render = depois.Keys.Where(k => k != eu).Select(k => GastoMs(antes, depois, k)).DefaultIfEmpty(0).Max();
            var ord = tempos.Skip(1).OrderBy(x => x).DefaultIfEmpty(0).ToList();
            int n = Math.Max(1, tempos.Count);
            _medidas.Add(string.Format(CultureInfo.InvariantCulture, "{0};{1};{2:0.0};{3:0.0};{4:0.0};{5:0.0};{6:0.0};{7:0.0};{8:0.0}",
                nome, tempos.Count, construir, ord.Average(), ord[(int)(ord.Count * 0.95)], ord.Max(), GastoMs(antes, depois, eu) / n, render / n, depois.Keys.Sum(k => GastoMs(antes, depois, k))));
        }

        private async Task MedirRepouso(string nome)
        {
            await Task.Delay(1000);
            var antes = CiclosPorLinha();
            var sw = Stopwatch.StartNew();
            await Task.Delay(3000);
            var depois = CiclosPorLinha();
            _medidas.Add(string.Format(CultureInfo.InvariantCulture, "repouso {0};;;;;;;;{1:0.00}% de um nucleo", nome, 100 * depois.Keys.Sum(k => GastoMs(antes, depois, k)) / sw.Elapsed.TotalMilliseconds));
        }

        private async Task CorrerMedicao()
        {
            _medidas.Insert(0, "cenario;fotogramas;construir_ms;media_ms;p95_ms;pior_ms;ui_ms/f;render_ms/f;cpu_total_ms");
            await MedirRepouso("inicio");
            foreach (var s in new[] { "Sites", "Empresa", "App", "glossario", "inicio", "Documentação", "Sites", "glossario", "inicio" })
            {
                IrPara(s);
                await Task.Delay(_passeio == null ? 700 : (int)_passeio.Duracao + 700);
            }
            if (Environment.GetEnvironmentVariable("PRIMETECH_HUB_MEDIR_SO") == "viagem") return;
            var proj = _catalog.Projetos.First(p => p.Grupo == "Sites");
            for (int i = 0; i < 2; i++)
            {
                await Medir("inicio>Sites", () => IrPara("Sites"), 2200);
                await Medir("Sites>ficha", () => AbrirFicha(proj, _cartoes[proj]));
                await Medir("ficha>Sites", () => FecharFicha());
                await Medir("Sites>Documentacao", () => IrPara("Documentação"), 2200);
                await Medir("Doc>Glossario", () => IrPara("glossario"), 2200);
                await Medir("Gloss>Equipa", () => IrPara("equipa"), 2200);
                await Medir("mes seguinte", () => MudarMes(_mesVisto.AddMonths(1)));
                await Medir("tarefas", () => IrParaEquipa("tarefas"));
                var tarefa = Dados.Tarefas.FirstOrDefault(t => t.Estado != EstadoTarefa.Feito);
                if (tarefa != null) await Medir("tarefa muda de coluna", () => { tarefa.Estado++; AtualizarConta(); });
                await Medir("calendario", () => IrParaEquipa("calendario"));
                await Medir("painel abre", () => AbrirEditorEvento(null, HojeLisboa));
                await Medir("painel fecha", () => FecharPainel());
                await Medir("nota aparece", () => Mensagem("Isto é uma nota de teste do medidor de animações.", TipoNota.Aviso));
                await Medir("Equipa>inicio", () => IrPara("inicio"), 3000);
                await Medir("rolar o inicio", () =>
                {
                    double y = 0;
                    var t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
                    t.Tick += (s, e) => { Rolagem.ScrollToVerticalOffset(y += 20); if (y > 600) t.Stop(); };
                    t.Start();
                });
            }
            Perguntar("Uma pergunta de teste?", "Só serve para ver como fica.", "Sim").ToString();
            await Task.Delay(700);
            FecharPainel();
            await MedirRepouso("fim");
        }
    }
}

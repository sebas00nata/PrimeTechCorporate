using System;
using System.Diagnostics;
using System.IO;

namespace PrimeTechHub.Core
{
    /// <summary>Abre uma ação fora do Hub (VS Code, Visual Studio, browser, Explorador). O visualizador é tratado pela janela.</summary>
    public static class Launcher
    {
        /// <exception cref="InvalidOperationException">Com uma mensagem para mostrar, quando falta o programa.</exception>
        public static void Run(ProjectAction a, ToolState tools)
        {
            switch (a.Kind)
            {
                case ActionKind.VsCode:
                    if (tools.VsCode == null)
                        throw new InvalidOperationException("O VS Code não está instalado. Carregue em \"Instalar agora\" na barra de cima.");
                    var exe = Tools.VsCodeExe(tools.VsCode);
                    if (exe != null)
                        Start(exe, Quote(a.Alvo));
                    else
                        Start(tools.VsCode, Quote(a.Alvo), hidden: true);
                    break;

                case ActionKind.VisualStudio:
                    if (tools.VisualStudio == null)
                        throw new InvalidOperationException("O Visual Studio não está instalado.");
                    Start(tools.VisualStudio, Quote(VisualStudioTarget(a.Alvo)));
                    break;

                case ActionKind.Folder:
                    Start("explorer.exe", Quote(a.Alvo));
                    break;

                default: // Browser, Shell (e Viewer, se a janela não o tratar)
                    Process.Start(new ProcessStartInfo(a.Alvo) { UseShellExecute = true });
                    break;
            }
        }

        /// <summary>
        /// A app (.NET MAUI) não compila num caminho com ç/ã (o aapt2 do Android parte).
        /// Se a junção C:\BussTrack apontar para a pasta da app, abre-se por lá.
        /// </summary>
        public static string VisualStudioTarget(string slnx)
        {
            const string junction = @"C:\BussTrack";
            try
            {
                var dir = Path.GetDirectoryName(slnx);
                if (IsAscii(dir) || !Directory.Exists(junction)) return slnx;
                var a = FinalPath(junction);
                var b = FinalPath(dir);
                if (a != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                    return Path.Combine(junction, Path.GetFileName(slnx));
            }
            catch (Exception) { }
            return slnx;
        }

        /// <summary>Caminho verdadeiro de uma pasta, já sem junções.</summary>
        private static string FinalPath(string dir)
        {
            using (var h = CreateFile(dir, 0, 7, IntPtr.Zero, 3 /* OPEN_EXISTING */, 0x02000000 /* BACKUP_SEMANTICS */, IntPtr.Zero))
            {
                if (h.IsInvalid) return null;
                var sb = new System.Text.StringBuilder(1024);
                var n = GetFinalPathNameByHandle(h, sb, sb.Capacity, 0);
                return n > 0 && n < sb.Capacity ? sb.ToString().TrimEnd('\\') : null;
            }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint disposition, uint flags, IntPtr template);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern int GetFinalPathNameByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle h, System.Text.StringBuilder path, int size, uint flags);

        private static bool IsAscii(string s)
        {
            foreach (var c in s) if (c > 127) return false;
            return true;
        }

        private static void Start(string file, string args, bool hidden = false)
        {
            Process.Start(new ProcessStartInfo(file, args)
            {
                UseShellExecute = !hidden,
                CreateNoWindow = hidden,
                WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal,
            });
        }

        private static string Quote(string s) => "\"" + s.TrimEnd('\\') + "\"";
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace PrimeTechHub.Core
{
    /// <summary>Procura no PC os programas de que o Hub precisa.</summary>
    public static class Tools
    {
        private const string WebView2ClientKey = @"Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";

        /// <param name="comVisualStudio">Procurar também o Visual Studio (abre outro programa, por isso só quando é preciso).</param>
        public static ToolState Detect(bool comVisualStudio)
        {
            var code = FindVsCode();
            return new ToolState
            {
                VsCode = code,
                FiveServer = HasFiveServer(),
                Git = HasGit(),
                WebView2 = HasWebView2(),
                VisualStudio = comVisualStudio ? FindVisualStudio() : null,
                Winget = HasWinget(),
            };
        }

        /// <summary>code.cmd (o VS Code), ou null.</summary>
        public static string FindVsCode()
        {
            var cands = new List<string>
            {
                Path.Combine(Env("LOCALAPPDATA"), @"Programs\Microsoft VS Code\bin\code.cmd"),
                Path.Combine(Env("ProgramFiles"), @"Microsoft VS Code\bin\code.cmd"),
                Path.Combine(Env("ProgramFiles(x86)"), @"Microsoft VS Code\bin\code.cmd"),
            };
            cands.AddRange(FromPath("code.cmd"));
            return cands.FirstOrDefault(File.Exists);
        }

        /// <summary>Code.exe ao lado do code.cmd: abre a janela sem mostrar a consola.</summary>
        public static string VsCodeExe(string codeCmd)
        {
            if (codeCmd == null) return null;
            var exe = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(codeCmd), "..", "Code.exe"));
            return File.Exists(exe) ? exe : null;
        }

        /// <summary>devenv.exe do Visual Studio mais recente, ou null.</summary>
        public static string FindVisualStudio()
        {
            var vswhere = Path.Combine(Env("ProgramFiles(x86)"), @"Microsoft Visual Studio\Installer\vswhere.exe");
            if (!File.Exists(vswhere)) return null;
            try
            {
                var psi = new ProcessStartInfo(vswhere, "-latest -prerelease -products * -property productPath")
                {
                    UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true,
                };
                using (var p = Process.Start(psi))
                {
                    var outp = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(5000);
                    var first = outp.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
                    return first != null && File.Exists(first) ? first : null;
                }
            }
            catch (Exception) { return null; }
        }

        public static bool HasFiveServer()
        {
            var ext = Path.Combine(Env("USERPROFILE"), @".vscode\extensions");
            return Directory.Exists(ext) && Directory.EnumerateDirectories(ext, Setup.FiveServerId + "-*").Any();
        }

        public static bool HasGit() =>
            FromPath("git.exe").Any(File.Exists)
            || File.Exists(Path.Combine(Env("ProgramFiles"), @"Git\cmd\git.exe"));

        public static bool HasWinget() =>
            FromPath("winget.exe").Any(File.Exists)
            || File.Exists(Path.Combine(Env("LOCALAPPDATA"), @"Microsoft\WindowsApps\winget.exe"));

        public static bool HasWebView2()
        {
            string[] keys =
            {
                @"SOFTWARE\WOW6432Node\" + WebView2ClientKey,
                @"SOFTWARE\" + WebView2ClientKey,
            };
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
                foreach (var k in keys)
                {
                    using (var key = hive.OpenSubKey(k))
                    {
                        var pv = key?.GetValue("pv") as string;
                        if (!string.IsNullOrEmpty(pv) && pv != "0.0.0.0") return true;
                    }
                }
            return false;
        }

        private static IEnumerable<string> FromPath(string exe) =>
            (Environment.GetEnvironmentVariable("PATH") ?? "")
                .Split(';')
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Select(d =>
                {
                    try { return Path.Combine(d.Trim().Trim('"'), exe); }
                    catch (ArgumentException) { return null; }
                })
                .Where(p => p != null);

        private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? "";
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PrimeTechHub.Core
{
    /// <summary>O que já está instalado no PC (preenchido pelo <see cref="Tools"/>).</summary>
    public class ToolState
    {
        /// <summary>Caminho do code.cmd, ou null.</summary>
        public string VsCode { get; set; }
        public bool FiveServer { get; set; }
        public bool Git { get; set; }
        public bool WebView2 { get; set; }
        /// <summary>Caminho do devenv.exe, ou null.</summary>
        public string VisualStudio { get; set; }
        public bool Winget { get; set; }
    }

    /// <summary>Uma coisa que falta instalar.</summary>
    public class Missing
    {
        public Missing(string nome, string wingetId, string pagina) { Nome = nome; WingetId = wingetId; Pagina = pagina; }
        public string Nome { get; }
        /// <summary>null para a extensão do VS Code.</summary>
        public string WingetId { get; }
        /// <summary>Página de download, para quando não há winget.</summary>
        public string Pagina { get; }
    }

    public static class Setup
    {
        public const string FiveServerId = "yandeu.five-server";

        public static readonly Missing VsCodeItem = new Missing("VS Code", "Microsoft.VisualStudioCode", "https://code.visualstudio.com/download");
        public static readonly Missing FiveServerItem = new Missing("Extensão Five Server", null, "https://marketplace.visualstudio.com/items?itemName=yandeu.five-server");
        public static readonly Missing GitItem = new Missing("Git", "Git.Git", "https://git-scm.com/download/win");
        public static readonly Missing WebView2Item = new Missing("WebView2", "Microsoft.EdgeWebView2Runtime", "https://developer.microsoft.com/microsoft-edge/webview2/");

        /// <summary>
        /// O que falta, pela ordem em que se instala. No modo simples (gestão) só conta o WebView2, para ler os documentos;
        /// o VS Code, o Five Server e o Git (este só no modo Colaborador) só são pedidos no modo programador.
        /// </summary>
        public static List<Missing> Check(ToolState s, HubMode mode, bool programador)
        {
            var falta = new List<Missing>();
            if (programador)
            {
                if (s.VsCode == null) falta.Add(VsCodeItem);
                if (!s.FiveServer) falta.Add(FiveServerItem);
                if (mode == HubMode.Colaborador && !s.Git) falta.Add(GitItem);
            }
            if (!s.WebView2) falta.Add(WebView2Item);
            return falta;
        }

        /// <summary>Script .cmd que instala o que falta com o winget e, no fim, a extensão Five Server.</summary>
        /// <param name="codePath">code.cmd já instalado, ou null (usa o sítio onde o winget o põe).</param>
        public static string BuildScript(List<Missing> falta, string codePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 65001 >nul");
            sb.AppendLine("title PrimeTech Hub - a instalar o que falta");
            sb.AppendLine("echo PrimeTech Hub: a instalar o que falta. Pode demorar alguns minutos.");
            sb.AppendLine("echo.");

            foreach (var m in falta.Where(m => m.WingetId != null))
            {
                sb.AppendLine("echo === " + m.Nome + " ===");
                sb.AppendLine("winget install --id " + m.WingetId + " -e --accept-package-agreements --accept-source-agreements");
                sb.AppendLine("echo.");
            }

            if (falta.Contains(FiveServerItem))
            {
                sb.AppendLine("echo === Extensão Five Server ===");
                if (codePath != null)
                {
                    sb.AppendLine("call \"" + codePath + "\" --install-extension " + FiveServerId);
                }
                else
                {
                    // O VS Code acabado de instalar ainda não está no PATH desta janela.
                    sb.AppendLine("set \"CODE=%LOCALAPPDATA%\\Programs\\Microsoft VS Code\\bin\\code.cmd\"");
                    sb.AppendLine("if not exist \"%CODE%\" set \"CODE=%ProgramFiles%\\Microsoft VS Code\\bin\\code.cmd\"");
                    sb.AppendLine("if exist \"%CODE%\" (call \"%CODE%\" --install-extension " + FiveServerId + ") else (echo Nao encontrei o VS Code: instale a extensao Five Server a mao.)");
                }
                sb.AppendLine("echo.");
            }

            sb.AppendLine("echo Feito. Pode fechar esta janela e voltar ao PrimeTech Hub.");
            sb.AppendLine("pause");
            return sb.ToString();
        }
    }
}

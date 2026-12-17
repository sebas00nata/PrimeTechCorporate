using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PrimeTechHub
{
    /// <summary>
    /// As DLLs do WebView2 vão dentro do .exe (recursos "emb.*"), para o Hub ser um só ficheiro.
    /// As DLLs .NET carregam-se da memória; o WebView2Loader.dll (nativo) é extraído para
    /// %LOCALAPPDATA%\PrimeTech Hub\bin, nunca para a pasta do repositório.
    /// </summary>
    internal static class EmbeddedAssemblies
    {
        public static string DataFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrimeTech Hub");

        /// <summary>Chamar antes de qualquer código que use o WebView2.</summary>
        public static void Install()
        {
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                var name = new AssemblyName(e.Name).Name;
                var bytes = Read("emb." + name + ".dll");
                return bytes == null ? null : Assembly.Load(bytes);
            };
        }

        /// <summary>Extrai o WebView2Loader.dll certo para este PC e devolve a pasta onde ficou.</summary>
        public static string ExtractLoader()
        {
            string arch;
            switch (RuntimeInformation.ProcessArchitecture)
            {
                case Architecture.X86: arch = "x86"; break;
                case Architecture.Arm64: arch = "arm64"; break;
                default: arch = "x64"; break;
            }

            var version = typeof(EmbeddedAssemblies).Assembly.GetName().Version.ToString();
            var dir = Path.Combine(DataFolder, "bin", version, arch);
            var dll = Path.Combine(dir, "WebView2Loader.dll");
            if (!File.Exists(dll))
            {
                Directory.CreateDirectory(dir);
                var bytes = Read("emb.WebView2Loader." + arch + ".dll")
                            ?? throw new InvalidOperationException("O WebView2Loader para " + arch + " não está dentro do Hub.");
                var tmp = dll + ".tmp";
                File.WriteAllBytes(tmp, bytes);
                File.Move(tmp, dll);
            }
            return dir;
        }

        private static byte[] Read(string resource)
        {
            using (var s = typeof(EmbeddedAssemblies).Assembly.GetManifestResourceStream(resource))
            {
                if (s == null) return null;
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }
    }
}

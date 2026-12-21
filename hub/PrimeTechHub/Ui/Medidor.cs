using System;
using System.Diagnostics;
using System.IO;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Mede o arranque: com PRIMETECH_HUB_MEDIR=ficheiro, escreve lá os milissegundos desde que o processo nasceu.
    /// Sem a variável não faz nada.
    /// </summary>
    internal static class Medidor
    {
        private static readonly string Ficheiro = Environment.GetEnvironmentVariable("PRIMETECH_HUB_MEDIR");

        public static bool Ligado => !string.IsNullOrEmpty(Ficheiro);

        public static void Marca(string nome)
        {
            if (!Ligado) return;
            double ms = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
            try { File.AppendAllText(Ficheiro, nome + "=" + ms.ToString("0") + Environment.NewLine); }
            catch (IOException) { }
        }
    }
}

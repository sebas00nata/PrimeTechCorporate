using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PrimeTechHub.Core
{
    /// <summary>O que este computador aguenta: nos mais fracos, o Hub deixa o trabalho pesado para quando for mesmo preciso.</summary>
    public static class Pc
    {
        private static readonly Lazy<bool> _fraco = new Lazy<bool>(() => EhFraco(Nucleos(), MemoriaGB()));

        /// <summary>PC com pouco processador ou pouca memória.</summary>
        public static bool Fraco => _fraco.Value;

        /// <summary>2 núcleos ou menos, ou menos de 5 GB (os PCs "de 4 GB" dizem 3,8). Valores por saber (0) não contam.</summary>
        public static bool EhFraco(int nucleos, double memoriaGB) =>
            (nucleos > 0 && nucleos <= 2) || (memoriaGB > 0 && memoriaGB < 5);

        /// <summary>Os núcleos que o Hub pode mesmo usar (o Windows pode limitar um programa a alguns).</summary>
        private static int Nucleos()
        {
            try
            {
                using (var p = Process.GetCurrentProcess())
                {
                    long mascara = p.ProcessorAffinity.ToInt64();
                    int n = 0;
                    for (; mascara != 0; mascara &= mascara - 1) n++;
                    return n > 0 ? n : Environment.ProcessorCount;
                }
            }
            catch (Exception) { return Environment.ProcessorCount; }
        }

        private static double MemoriaGB()
        {
            var m = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
            return GlobalMemoryStatusEx(ref m) ? m.TotalPhys / (1024.0 * 1024 * 1024) : 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatus
        {
            public uint Length, MemoryLoad;
            public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus m);
    }
}

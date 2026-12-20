using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Input;
using Microsoft.Win32.SafeHandles;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// O cursor do site (busstrack/js/cursor.js) como cursor do Windows: um pontinho de 5 px, sem contorno,
    /// com o ponto quente ao centro. Por ser um cursor verdadeiro, segue o rato sem atraso nenhum.
    /// </summary>
    internal static class DotCursor
    {
        /// <summary>Cor do pontinho nos fundos escuros.</summary>
        public static readonly Color NoEscuro = Color.FromArgb(0x38, 0xBD, 0xF8);
        /// <summary>Cor do pontinho nos fundos claros (botões azuis, logótipo).</summary>
        public static readonly Color NoClaro = Color.FromArgb(0x03, 0x69, 0xA1);

        public static Cursor Create(Color cor, double escala)
        {
            try
            {
                const int lado = 32;
                double d = Math.Max(5, 5 * escala); // 5 px "do site" = 5 × escala do ecrã
                using (var bmp = new Bitmap(lado, lado, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                    using (var b = new SolidBrush(cor))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        float c = lado / 2f;
                        g.FillEllipse(b, (float)(c - d / 2), (float)(c - d / 2), (float)d, (float)d);
                    }

                    IntPtr icon = bmp.GetHicon();
                    try
                    {
                        if (!GetIconInfo(icon, out var info)) return Cursors.Arrow;
                        try
                        {
                            info.fIcon = false;
                            info.xHotspot = lado / 2;
                            info.yHotspot = lado / 2;
                            var cur = CreateIconIndirect(ref info);
                            if (cur == IntPtr.Zero) return Cursors.Arrow;
                            return System.Windows.Interop.CursorInteropHelper.Create(new SafeCursorHandle(cur));
                        }
                        finally
                        {
                            if (info.hbmColor != IntPtr.Zero) DeleteObject(info.hbmColor);
                            if (info.hbmMask != IntPtr.Zero) DeleteObject(info.hbmMask);
                        }
                    }
                    finally
                    {
                        DestroyIcon(icon);
                    }
                }
            }
            catch (Exception)
            {
                return Cursors.Arrow; // sem cursor próprio, o Hub continua a funcionar
            }
        }

        private sealed class SafeCursorHandle : SafeHandleZeroOrMinusOneIsInvalid
        {
            public SafeCursorHandle(IntPtr h) : base(true) => SetHandle(h);
            protected override bool ReleaseHandle() => DestroyIcon(handle);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ICONINFO
        {
            public bool fIcon;
            public int xHotspot;
            public int yHotspot;
            public IntPtr hbmMask;
            public IntPtr hbmColor;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO info);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CreateIconIndirect(ref ICONINFO info);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);
    }
}

using System;

namespace PrimeTechHub.Mapa
{
    /// <summary>Uma imagem pequena já desenhada (o autocarro, o nome de uma terra) que se cola no mapa. Cores já multiplicadas pela opacidade.</summary>
    public sealed class Selo
    {
        public readonly int[] Pontos;
        public readonly int Largura, Altura;

        public Selo(int[] pontos, int largura, int altura) { Pontos = pontos; Largura = largura; Altura = altura; }

        /// <summary>Cola o selo com o centro em (<paramref name="cx"/>, <paramref name="cy"/>), só nas linhas de <paramref name="de"/> a <paramref name="ate"/>.</summary>
        /// <param name="opaca">0 a 256.</param>
        public unsafe void Colar(int[] destino, int largura, int altura, float cx, float cy, float escala, int opaca, int de, int ate)
        {
            if (opaca <= 0 || escala <= 0.05f) return;
            bool certo = Math.Abs(escala - 1) < 0.01f;
            if (certo) escala = 1;
            float x0 = cx - Largura * escala / 2, y0 = cy - Altura * escala / 2;
            if (certo) { x0 = (float)Math.Round(x0); y0 = (float)Math.Round(y0); }
            int yi = Math.Max(Math.Max(0, de), (int)Math.Floor(y0)), yf = Math.Min(Math.Min(altura, ate), (int)Math.Ceiling(y0 + Altura * escala));
            int xi = Math.Max(0, (int)Math.Floor(x0)), xf = Math.Min(largura, (int)Math.Ceiling(x0 + Largura * escala));
            if (yi >= yf || xi >= xf) return;
            fixed (int* p = Pontos, d = destino)
            {
                for (int y = yi; y < yf; y++)
                {
                    float v = (y + 0.5f - y0) / escala - 0.5f;
                    int* o = d + y * largura;
                    for (int x = xi; x < xf; x++)
                    {
                        uint c;
                        if (certo)
                        {
                            int px = x - (int)x0, py = y - (int)y0;
                            if ((uint)px >= (uint)Largura || (uint)py >= (uint)Altura) continue;
                            c = (uint)p[py * Largura + px];
                        }
                        else c = Suave(p, (x + 0.5f - x0) / escala - 0.5f, v);
                        if (c == 0) continue;
                        uint t = (uint)opaca;
                        if (t < 256) c = ((((c >> 8) & 0xFF00FF) * t) & 0xFF00FF00) | ((((c & 0xFF00FF) * t) >> 8) & 0xFF00FF);
                        uint a = 256 - (c >> 24) - (c >> 31), f = (uint)o[x];
                        o[x] = (int)((((f & 0xFF00FF) * a >> 8) & 0xFF00FF) + (((f & 0xFF00) * a >> 8) & 0xFF00) + (c & 0xFFFFFF));
                    }
                }
            }
        }

        private unsafe uint Suave(int* p, float u, float v)
        {
            int x = (int)Math.Floor(u), y = (int)Math.Floor(v);
            uint fx = (uint)((u - x) * 256), fy = (uint)((v - y) * 256);
            uint A = Ler(p, x, y), B = Ler(p, x + 1, y), C = Ler(p, x, y + 1), D = Ler(p, x + 1, y + 1);
            if ((A | B | C | D) == 0) return 0;
            uint w3 = fx * fy >> 8, w1 = fx - w3, w2 = fy - w3, w0 = 256 - fx - fy + w3;
            uint rb = ((A & 0xFF00FF) * w0 + (B & 0xFF00FF) * w1 + (C & 0xFF00FF) * w2 + (D & 0xFF00FF) * w3) >> 8 & 0xFF00FF;
            uint ag = ((A >> 8 & 0xFF00FF) * w0 + (B >> 8 & 0xFF00FF) * w1 + (C >> 8 & 0xFF00FF) * w2 + (D >> 8 & 0xFF00FF) * w3) & 0xFF00FF00;
            return ag | rb;
        }

        private unsafe uint Ler(int* p, int x, int y) => (uint)x < (uint)Largura && (uint)y < (uint)Altura ? (uint)p[y * Largura + x] : 0;
    }
}

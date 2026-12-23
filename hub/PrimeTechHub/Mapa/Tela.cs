using System;
using System.Threading.Tasks;

namespace PrimeTechHub.Mapa
{
    /// <summary>
    /// As formas de uma camada da imagem, por ordem. Cada camada junta-se numa linha de execução sua; as de cima tapam as de baixo.
    /// </summary>
    public sealed class Camada
    {
        internal struct Mancha
        {
            public int De, Ate, Cor;
            public float Topo, Fundo, Opaca;
            public bool Nevoa;
        }

        // As arestas de todas as formas (x0, y0, x1, y1) e, por forma, quais são as suas.
        internal float[] Arestas = new float[1 << 14];
        internal Mancha[] Manchas = new Mancha[64];
        internal int Quantas;
        private int _nArestas, _altura, _de, _cor;
        private float _topo, _fundo, _opaca;
        private bool _nevoa;

        // Rascunhos de quem está a juntar formas nesta camada.
        internal float[] Linha = new float[512], Extra = new float[512], Raio = new float[256];

        internal void Comecar(int altura)
        {
            _altura = altura;
            _nArestas = Quantas = 0;
        }

        /// <summary>Começa uma mancha de uma só cor. <paramref name="nevoa"/>: é chão, e por isso perde-se na distância.</summary>
        public void Abrir(int cor, bool nevoa = false, float opaca = 1)
        {
            _de = _nArestas;
            _cor = cor;
            _nevoa = nevoa;
            _opaca = opaca;
            _topo = float.MaxValue;
            _fundo = float.MinValue;
        }

        public void Aresta(float x0, float y0, float x1, float y1)
        {
            float a = Math.Min(y0, y1), b = Math.Max(y0, y1);
            if (b <= 0 || a >= _altura || a == b || float.IsNaN(x0 + x1 + a + b)) return;
            if (_nArestas + 4 > Arestas.Length) Array.Resize(ref Arestas, Arestas.Length * 2);
            Arestas[_nArestas++] = x0;
            Arestas[_nArestas++] = y0;
            Arestas[_nArestas++] = x1;
            Arestas[_nArestas++] = y1;
            if (a < _topo) _topo = a;
            if (b > _fundo) _fundo = b;
        }

        /// <summary>Um quadrilátero, sempre virado para o mesmo lado: assim várias peças da mesma mancha juntam-se em vez de se anularem.</summary>
        public void Quadro(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy)
        {
            float area = (cx - ax) * (dy - by) - (dx - bx) * (cy - ay);
            if (area < 0) { Aresta(ax, ay, dx, dy); Aresta(dx, dy, cx, cy); Aresta(cx, cy, bx, by); Aresta(bx, by, ax, ay); }
            else { Aresta(ax, ay, bx, by); Aresta(bx, by, cx, cy); Aresta(cx, cy, dx, dy); Aresta(dx, dy, ax, ay); }
        }

        /// <summary>Um troço de linha, com espessuras diferentes nas pontas (a perspetiva).</summary>
        public void Troco(float x0, float y0, float r0, float x1, float y1, float r1)
        {
            float dx = x1 - x0, dy = y1 - y0, c = (float)Math.Sqrt(dx * dx + dy * dy);
            if (c < 1e-4f) return;
            float nx = -dy / c, ny = dx / c;
            Quadro(x0 + nx * r0, y0 + ny * r0, x1 + nx * r1, y1 + ny * r1, x1 - nx * r1, y1 - ny * r1, x0 - nx * r0, y0 - ny * r0);
        }

        public void Bola(float x, float y, float r)
        {
            int n = r > 12 ? 20 : r > 5 ? 12 : 8;
            float ax = x + r, ay = y;
            for (int i = 1; i <= n; i++)
            {
                double a = 2 * Math.PI * i / n;
                float bx = i == n ? x + r : x + r * (float)Math.Cos(a), by = i == n ? y : y + r * (float)Math.Sin(a);
                Aresta(ax, ay, bx, by);
                ax = bx;
                ay = by;
            }
        }

        public void Fechar()
        {
            if (_nArestas == _de) return;
            if (Quantas == Manchas.Length) Array.Resize(ref Manchas, Manchas.Length * 2);
            Manchas[Quantas++] = new Mancha { De = _de, Ate = _nArestas, Cor = _cor, Topo = _topo, Fundo = _fundo, Nevoa = _nevoa, Opaca = _opaca };
        }
    }

    /// <summary>
    /// Pinta as camadas numa imagem, com os contornos suaves, às faixas: uma por núcleo. Não guarda nada de uma imagem para a outra,
    /// só reaproveita a memória.
    /// </summary>
    public sealed class Tela
    {
        private float[][] _soma = new float[0][];

        public readonly Camada[] Camadas;
        public int Largura { get; private set; }
        public int Altura { get; private set; }
        public int[] Pontos { get; private set; } = new int[0];

        /// <summary>Quantas faixas se pintam ao mesmo tempo (os testes comparam 1 com várias).</summary>
        public int Faixas = Math.Max(1, Math.Min(12, Environment.ProcessorCount));

        public Tela(int camadas = 1)
        {
            Camadas = new Camada[camadas];
            for (int i = 0; i < camadas; i++) Camadas[i] = new Camada();
        }

        public void Comecar(int largura, int altura)
        {
            if (largura != Largura || altura != Altura)
            {
                Largura = largura;
                Altura = altura;
                Pontos = new int[largura * altura];
            }
            foreach (var c in Camadas) c.Comecar(altura);
        }

        // ---------- Pintar ----------

        /// <param name="chao">A cor do chão em cada linha do ecrã, já com a névoa.</param>
        /// <param name="nevoa">Quanto a névoa tapa em cada linha do ecrã (0 a 256).</param>
        /// <param name="corNevoa">A cor da névoa.</param>
        /// <param name="porCima">O que se faz no fim a cada faixa de linhas (véu, nomes): de, até.</param>
        public void Pintar(int[] chao, int[] nevoa, int corNevoa, Action<int, int> porCima = null)
        {
            int faixas = Math.Max(1, Math.Min(Faixas, Altura));
            if (_soma.Length < faixas) Array.Resize(ref _soma, faixas);
            void Uma(int f)
            {
                int de = (int)((long)Altura * f / faixas), ate = (int)((long)Altura * (f + 1) / faixas);
                int precisa = (Largura + 2) * (ate - de);
                if (_soma[f] == null || _soma[f].Length < precisa) _soma[f] = new float[precisa];
                Faixa(_soma[f], de, ate, chao, nevoa, corNevoa);
                porCima?.Invoke(de, ate);
            }
            if (faixas == 1) Uma(0);
            else Parallel.For(0, faixas, Uma);
        }

        private unsafe void Faixa(float[] soma, int de, int ate, int[] chao, int[] nevoa, int corNevoa)
        {
            int largura = Largura, passo = largura + 2, linhas = ate - de;
            var min = new int[linhas];
            var max = new int[linhas];
            fixed (int* pontos = Pontos)
            fixed (float* s = soma)
            {
                for (int y = de; y < ate; y++)
                {
                    int c = chao[y];
                    int* o = pontos + y * largura;
                    for (int x = 0; x < largura; x++) o[x] = c;
                }
                foreach (var camada in Camadas)
                fixed (float* ar = camada.Arestas)
                for (int m = 0; m < camada.Quantas; m++)
                {
                    var mancha = camada.Manchas[m];
                    if (mancha.Fundo <= de || mancha.Topo >= ate) continue;
                    int y0 = Math.Max(de, (int)mancha.Topo), y1 = Math.Min(ate, (int)Math.Ceiling(mancha.Fundo));
                    for (int y = y0; y < y1; y++) { min[y - de] = int.MaxValue; max[y - de] = -1; }
                    for (int i = mancha.De; i < mancha.Ate; i += 4)
                        Acumular(s, passo, largura, de, y0, y1, ar[i], ar[i + 1], ar[i + 2], ar[i + 3], min, max);
                    for (int y = y0; y < y1; y++)
                    {
                        int a = min[y - de], b = max[y - de];
                        if (b < 0) continue;
                        float* linha = s + (y - de) * passo;
                        int* o = pontos + y * largura;
                        int cor = mancha.Nevoa ? Misturar(mancha.Cor, corNevoa, nevoa[y]) : mancha.Cor;
                        uint rb = (uint)cor & 0xFF00FF, g = (uint)cor & 0xFF00;
                        float opaca = mancha.Opaca * 256, ac = 0;
                        int fim = Math.Min(b, largura - 1);
                        for (int x = a; x <= fim; x++)
                        {
                            ac += linha[x];
                            linha[x] = 0;
                            float v = ac < 0 ? -ac : ac;
                            if (v < 0.004f)
                            {
                                // Nada aqui: salta de quatro em quatro pontos até à próxima aresta.
                                while (x + 4 <= fim && *(long*)(linha + x + 1) == 0 && *(long*)(linha + x + 3) == 0) x += 4;
                                continue;
                            }
                            int t = (int)((v > 1 ? 1 : v) * opaca);
                            if (t >= 256) { o[x] = cor; continue; }
                            uint d = (uint)o[x], u = (uint)t, w = 256 - u;
                            o[x] = (int)((((rb * u + (d & 0xFF00FF) * w) >> 8) & 0xFF00FF) | (((g * u + (d & 0xFF00) * w) >> 8) & 0xFF00));
                        }
                        for (int x = Math.Max(a, fim + 1); x <= b; x++) linha[x] = 0;
                    }
                }
            }
        }

        /// <summary>
        /// Soma, em cada ponto, quanto da sua área fica à direita da aresta. Ao correr depois a linha a somar, sai a parte tapada de cada ponto.
        /// </summary>
        private static unsafe void Acumular(float* s, int passo, int largura, int de, int yMin, int yMax,
            float x0, float y0, float x1, float y1, int[] min, int[] max)
        {
            float dir = 1;
            if (y0 > y1) { var t = x0; x0 = x1; x1 = t; t = y0; y0 = y1; y1 = t; dir = -1; }
            if (y1 <= yMin || y0 >= yMax) return;
            float dxdy = (x1 - x0) / (y1 - y0), x = x0;
            if (y0 < yMin) { x += (yMin - y0) * dxdy; y0 = yMin; }
            int fim = Math.Min(yMax, (int)Math.Ceiling(y1));
            for (int y = (int)y0; y < fim; y++)
            {
                float dy = Math.Min(y + 1, y1) - Math.Max(y, y0);
                if (dy <= 0) continue;
                float prox = x + dxdy * dy, d = dy * dir;
                float a = x < prox ? x : prox, b = x < prox ? prox : x;
                x = prox;
                if (a < 0) a = 0; else if (a > largura) a = largura;
                if (b < 0) b = 0; else if (b > largura) b = largura;
                float* l = s + (y - de) * passo;
                int ai = (int)a, bi = (int)Math.Ceiling(b);
                if (ai < min[y - de]) min[y - de] = ai;
                if (bi <= ai + 1)
                {
                    float meio = 0.5f * (a + b) - ai;
                    l[ai] += d - d * meio;
                    l[ai + 1] += d * meio;
                    if (ai + 1 > max[y - de]) max[y - de] = ai + 1;
                }
                else
                {
                    float k = 1 / (b - a), af = a - ai, a0 = 0.5f * k * (1 - af) * (1 - af), bf = b - bi + 1, am = 0.5f * k * bf * bf;
                    l[ai] += d * a0;
                    if (bi == ai + 2) l[ai + 1] += d * (1 - a0 - am);
                    else
                    {
                        float a1 = k * (1.5f - af);
                        l[ai + 1] += d * (a1 - a0);
                        for (int i = ai + 2; i < bi - 1; i++) l[i] += d * k;
                        float a2 = a1 + (bi - ai - 3) * k;
                        l[bi - 1] += d * (1 - a2 - am);
                    }
                    l[bi] += d * am;
                    if (bi > max[y - de]) max[y - de] = bi;
                }
            }
        }

        /// <summary>De <paramref name="a"/> para <paramref name="b"/>: t de 0 a 256.</summary>
        public static int Misturar(int a, int b, int t)
        {
            uint u = (uint)t, w = 256 - u, x = (uint)a, y = (uint)b;
            return (int)(((((x & 0xFF00FF) * w + (y & 0xFF00FF) * u) >> 8) & 0xFF00FF) | ((((x & 0xFF00) * w + (y & 0xFF00) * u) >> 8) & 0xFF00));
        }
    }
}

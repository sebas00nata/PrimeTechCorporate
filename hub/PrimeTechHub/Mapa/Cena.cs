using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PrimeTechHub.Mapa
{
    /// <summary>Um autocarro no mapa.</summary>
    public struct AutocarroNoMapa
    {
        /// <summary>0 = vê-se bem; 1 = já não se vê.</summary>
        public double Apagado;

        public double X, Y;
        public Selo Selo;
    }

    /// <summary>O que muda de uma imagem para a outra, além da câmara.</summary>
    public sealed class Extras
    {
        public List<AutocarroNoMapa> Autocarros = new List<AutocarroNoMapa>();

        /// <summary>A linha onde se está: a que tem luz e as paragens à vista, e a única que se vê de perto.</summary>
        public int Linha;

        /// <summary>A estrada em «P» da abertura: os pontos no terreno, a largura em metros e quanto se vê (0 a 1).</summary>
        public Forma Marca;
        public double MarcaVe;

        /// <summary>A imagem do que estava no ecrã antes, e quanto ainda se vê dela (0 a 256).</summary>
        public int[] Antes;
        public int AntesVe;
    }

    /// <summary>
    /// O que se desenha do mapa e por que ordem: chão, água, estradas, linhas, edifícios, paragens, nomes e o véu por trás do texto.
    /// Guarda rascunhos de uma imagem para a outra, por isso só desenha uma de cada vez.
    /// </summary>
    public sealed class Cena
    {
        public const int Fundo = 0x0B1220;
        private const int Horizonte = 0x101D33;
        private const int Terra = 0x122036, Urbano = 0x192B47, Verde = 0x12302F, Agua = 0x104A72, Rua = 0x33486B, Estrada = 0x405A85, Berma = 0x080E1A,
            FaceEscura = 0x1C2F50, FaceClara = 0x2A4470, Telhado = 0x44639A;

        /// <summary>Os edifícios são mais altos do que na realidade: com a altura certa, vistos daqui, pareciam deitados.</summary>
        private const double Relevo = 1.7;

        private readonly MapaDados _m;
        private readonly Dictionary<string, Selo> _nomes;
        private readonly Selo _credito;
        private int[] _chao = new int[0], _nevoa = new int[0], _veu = new int[0];
        private readonly List<Casa> _casas = new List<Casa>();
        private readonly List<Colado> _colados = new List<Colado>();

        private struct Casa { public Forma F; public float Z; }

        private struct Colado { public Selo S; public float X, Y, Escala; public int Opaca; public bool PorCima; }

        /// <summary>Onde ficou o centro de um selo na última imagem (para os testes); null se não se desenhou.</summary>
        internal (float X, float Y)? OndeFicou(Selo s)
        {
            foreach (var c in _colados) if (c.S == s) return (c.X, c.Y);
            return null;
        }

        /// <param name="nomes">O nome já desenhado de cada terra.</param>
        /// <param name="credito">A linha com a origem dos dados, que fica sempre no canto.</param>
        public Cena(MapaDados m, Dictionary<string, Selo> nomes, Selo credito)
        {
            _m = m;
            _nomes = nomes ?? new Dictionary<string, Selo>();
            _credito = credito;
        }

        // As camadas, de baixo para cima. Os edifícios repartem-se por várias porque são muitos.
        private const int Chao = 0, Rios = 1, Ruas = 2, Estradas = 3, PartesDeEstradas = 3, Percursos = 6, Predios = 7, PartesDePredios = 4, Sinais = 11;
        public const int Camadas = 12;

        /// <param name="tela">Feita com <see cref="Camadas"/> camadas.</param>
        public void Desenhar(Tela tela, Pose pose, int largura, int altura, Extras extras)
        {
            tela.Comecar(largura, altura);
            var p = new Projecao(pose, largura, altura);
            double perto = Trajeto.Suave((pose.Escala - 0.03) / 0.09);
            Parallel.Invoke(
                () => { Distancia(p, altura); Veu(pose, largura); JuntarChao(tela.Camadas[Chao], p); },
                () => JuntarRios(tela.Camadas[Rios], p, pose),
                () =>
                {
                    if (perto <= 0) return;
                    var c = tela.Camadas[Ruas];
                    c.Abrir(Rua, true, (float)perto);
                    foreach (var f in _m.Ruas) Linha(c, p, f, f.Medida, 0.7f, 60, 0);
                    c.Fechar();
                },
                () => Parallel.For(0, PartesDeEstradas, parte =>
                {
                    var c = tela.Camadas[Estradas + parte];
                    c.Abrir(Estrada, true, (float)(0.6 + 0.4 * perto));
                    // De longe só se veem as estradas largas; as outras seriam um borrão.
                    for (int i = parte; i < _m.Estradas.Length; i += PartesDeEstradas)
                    {
                        var f = _m.Estradas[i];
                        if (pose.Escala > 0.03 || f.Medida > 12) Linha(c, p, f, f.Medida, 1f, 60, 0);
                    }
                    c.Fechar();
                }),
                () =>
                {
                    var c = tela.Camadas[Percursos];
                    Linhas(c, p, pose, perto, extras.Linha);
                    if (extras.Marca == null || extras.MarcaVe <= 0) return;
                    c.Abrir(0x38BDF8, false, (float)extras.MarcaVe);
                    Linha(c, p, extras.Marca, extras.Marca.Medida, 1, 4000, 0);
                    c.Fechar();
                },
                () => Edificios(tela, p, pose));

            _colados.Clear();
            Paragens(tela.Camadas[Sinais], p, pose, largura, altura, extras);
            // Nas páginas que ocupam a largura toda, um nome ou um autocarro por trás do texto só atrapalhava.
            if (pose.VeuTodo > 0)
                for (int i = 0; i < _colados.Count; i++)
                {
                    var c = _colados[i];
                    c.Opaca = (int)(c.Opaca * (1 - Trajeto.Suave(pose.VeuTodo / 0.6)));
                    _colados[i] = c;
                }
            // O crédito está sempre na barra de cima; só a abertura é que a tapa.
            if (_credito != null && extras.Marca != null)
                _colados.Add(new Colado { S = _credito, X = largura - _credito.Largura / 2f - 14, Y = altura - _credito.Altura / 2f - 8, Escala = 1, Opaca = 256, PorCima = true });

            var pontos = tela.Pontos;
            tela.Pintar(_chao, _nevoa, Horizonte, (de, ate) =>
            {
                foreach (var c in _colados) if (!c.PorCima) c.S.Colar(pontos, largura, altura, c.X, c.Y, c.Escala, c.Opaca, de, ate);
                Escurecer(pontos, largura, de, ate);
                foreach (var c in _colados) if (c.PorCima) c.S.Colar(pontos, largura, altura, c.X, c.Y, c.Escala, c.Opaca, de, ate);
                if (extras.Antes != null && extras.AntesVe > 0 && extras.Antes.Length == pontos.Length)
                    for (int i = de * largura, f = ate * largura; i < f; i++) pontos[i] = Tela.Misturar(pontos[i], extras.Antes[i] & 0xFFFFFF, extras.AntesVe);
            });
        }

        /// <summary>As linhas e as paragens acompanham o tamanho da imagem, para num ecrã de 4K não ficarem fios.</summary>
        private static float Tamanho(Projecao p) => (float)Math.Max(0.75, Math.Min(2, p.Altura / 1000.0));

        // ---------- Luz ----------

        /// <summary>A quantas vezes a distância do centro já não se vê nada.</summary>
        public const double FimDaNevoa = 5.4;

        private static double Nevoa(double longe) => Trajeto.Suave((longe - 1.35) / (FimDaNevoa - 1.35));

        private void Distancia(Projecao p, int altura)
        {
            if (_chao.Length != altura) { _chao = new int[altura]; _nevoa = new int[altura]; }
            int ceu = -1;
            for (int y = 0; y < altura; y++)
            {
                double longe = p.Longe(y + 0.5);
                _nevoa[y] = double.IsInfinity(longe) ? 256 : (int)(256 * Nevoa(longe));
                _chao[y] = Tela.Misturar(Terra, Horizonte, _nevoa[y]);
                if (_nevoa[y] == 256) ceu = y;
            }
            // Acima do horizonte, o céu escurece até à cor da janela.
            for (int y = 0; y <= ceu; y++) _chao[y] = Tela.Misturar(Horizonte, Fundo, (int)(256 * Trajeto.Suave((ceu - y) / (altura * 0.3))));
        }

        private void Veu(Pose pose, int largura)
        {
            if (_veu.Length != largura) _veu = new int[largura];
            for (int x = 0; x < largura; x++)
            {
                double esquerda = pose.VeuEsquerda * (1 - Trajeto.Suave(((double)x / largura - 0.46) / 0.32));
                _veu[x] = (int)(256 * Math.Max(0, Math.Min(1, Math.Max(pose.VeuTodo, esquerda))));
            }
        }

        private static readonly uint[] Grao = { 8, 136, 40, 168, 200, 72, 232, 104, 56, 184, 24, 152, 248, 120, 216, 88 };

        private void Escurecer(int[] pontos, int largura, int de, int ate)
        {
            int fim = largura;
            while (fim > 0 && _veu[fim - 1] == 0) fim--;
            for (int y = de; y < ate; y++)
                for (int x = 0, i = y * largura; x < fim; x++, i++)
                {
                    // O arredondamento muda de ponto para ponto: sem isto, um escurecer tão suave aparece às riscas.
                    uint grao = Grao[(y & 3) << 2 | (x & 3)], u = (uint)_veu[x], w = 256 - u, c = (uint)pontos[i];
                    pontos[i] = (int)((((c & 0xFF00FF) * w + (Fundo & 0xFF00FF) * u + grao * 0x10001) >> 8 & 0xFF00FF)
                        | (((c & 0xFF00) * w + (Fundo & 0xFF00) * u + (grao << 8)) >> 8 & 0xFF00));
                }
        }

        // ---------- Chão ----------

        private void JuntarChao(Camada c, Projecao p)
        {
            Poligonos(c, p, _m.Urbano, Urbano);
            Poligonos(c, p, _m.Verde, Verde);
            Poligonos(c, p, _m.Agua, Agua);
            Poligonos(c, p, _m.Ilhas, Terra);
        }

        private void JuntarRios(Camada c, Projecao p, Pose pose)
        {
            c.Abrir(Agua, true);
            foreach (var f in _m.Rios) Linha(c, p, f, f.Medida, pose.Escala < 0.03 ? 0.8f : 1.2f, 400, 0);
            c.Fechar();
        }

        private void Poligonos(Camada tela, Projecao p, Forma[] formas, int cor)
        {
            tela.Abrir(cor, true);
            foreach (var f in formas)
                if (p.PodeVerse(f.X, f.Y, f.Raio) && f.Raio * p.Foco / p.Distancia > 1.5) Poligono(tela, p, f);
            tela.Fechar();
        }

        /// <summary>Um polígono do chão, cortado no que fica atrás da câmara.</summary>
        private void Poligono(Camada tela, Projecao p, Forma f)
        {
            int n = f.Pontos.Length / 2;
            float perto = (float)p.Perto;
            bool primeiro = true;
            float sx = 0, sy = 0, ix = 0, iy = 0;
            void Ponto(float x, float y, float z)
            {
                p.Ecra(x, y, z, out var a, out var b);
                if (primeiro) { ix = sx = a; iy = sy = b; primeiro = false; return; }
                if (Math.Abs(a - sx) + Math.Abs(b - sy) < 0.7f) return;
                tela.Aresta(sx, sy, a, b);
                sx = a;
                sy = b;
            }
            p.Ver(f.Pontos[2 * n - 2], f.Pontos[2 * n - 1], 0, out var ax, out var ay, out var az);
            for (int i = 0; i < n; i++)
            {
                p.Ver(f.Pontos[2 * i], f.Pontos[2 * i + 1], 0, out var bx, out var by, out var bz);
                if (az > perto != bz > perto)
                {
                    float t = (perto - az) / (bz - az);
                    Ponto(ax + (bx - ax) * t, ay + (by - ay) * t, perto);
                }
                if (bz > perto) Ponto(bx, by, bz);
                ax = bx; ay = by; az = bz;
            }
            if (!primeiro) tela.Aresta(sx, sy, ix, iy);
        }

        /// <summary>Uma linha do chão, com a largura em metros mas nunca mais fina do que <paramref name="minimo"/> pontos.</summary>
        /// <param name="desvio">Quantos pontos do ecrã se afasta para o lado (as linhas que partilham a estrada ficam lado a lado).</param>
        private void Linha(Camada tela, Projecao p, Forma f, float metros, float minimo, float maximo, float desvio)
        {
            if (!p.PodeVerse(f.X, f.Y, f.Raio)) return;
            int n = f.Pontos.Length / 2, k = 0;
            float perto = (float)p.Perto;
            if (tela.Raio.Length < n + 2) { tela.Raio = new float[n + 2]; tela.Linha = new float[2 * n + 4]; }
            float[] linha = tela.Linha, raio = tela.Raio;
            void Largar()
            {
                if (k > 1)
                {
                    if (desvio != 0) Desviar(tela, k, desvio);
                    if (raio[0] > 1.2f) tela.Bola(linha[0], linha[1], raio[0]);
                    for (int i = 1; i < k; i++)
                    {
                        tela.Troco(linha[2 * i - 2], linha[2 * i - 1], raio[i - 1], linha[2 * i], linha[2 * i + 1], raio[i]);
                        if (raio[i] > 1.2f && (i == k - 1 || Vira(linha, i) * raio[i] > 0.4f)) tela.Bola(linha[2 * i], linha[2 * i + 1], raio[i]);
                    }
                }
                k = 0;
            }
            void Ponto(float x, float y, float z, bool ultimo)
            {
                p.Ecra(x, y, z, out var a, out var b);
                if (k > 0 && !ultimo && Math.Abs(a - linha[2 * k - 2]) + Math.Abs(b - linha[2 * k - 1]) < Math.Max(1.8f, raio[k - 1] * 0.7f)) return;
                float vezes = (float)(p.Foco / z), longe = (float)Math.Min(1, p.Distancia / z);
                linha[2 * k] = a;
                linha[2 * k + 1] = b;
                raio[k++] = Math.Max(minimo * (0.35f + 0.65f * longe), Math.Min(maximo, metros * vezes)) / 2;
            }
            float ax = 0, ay = 0, az = 0;
            for (int i = 0; i < n; i++)
            {
                p.Ver(f.Pontos[2 * i], f.Pontos[2 * i + 1], 0, out var bx, out var by, out var bz);
                if (i > 0 && az > perto != bz > perto)
                {
                    float t = (perto - az) / (bz - az);
                    Ponto(ax + (bx - ax) * t, ay + (by - ay) * t, perto, true);
                    if (bz <= perto) Largar();
                }
                if (bz > perto) Ponto(bx, by, bz, i == n - 1);
                ax = bx; ay = by; az = bz;
            }
            Largar();
        }

        /// <summary>Quanto a linha vira num ponto (o seno do ângulo): a direito não é preciso arredondar a junta.</summary>
        private static float Vira(float[] l, int i)
        {
            float ax = l[2 * i] - l[2 * i - 2], ay = l[2 * i + 1] - l[2 * i - 1], bx = l[2 * i + 2] - l[2 * i], by = l[2 * i + 3] - l[2 * i + 1];
            float comprido = (float)Math.Sqrt((ax * ax + ay * ay) * (bx * bx + by * by)) + 1e-6f;
            return ax * bx + ay * by < 0 ? 1 : Math.Abs(ax * by - ay * bx) / comprido;
        }

        private static void Desviar(Camada c, int k, float desvio)
        {
            if (c.Extra.Length < 2 * k) c.Extra = new float[2 * k + 64];
            float[] v = c.Extra, linha = c.Linha;
            for (int i = 0; i < k; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(k - 1, i + 1);
                float dx = linha[2 * b] - linha[2 * a], dy = linha[2 * b + 1] - linha[2 * a + 1], comprido = (float)Math.Sqrt(dx * dx + dy * dy) + 1e-3f;
                v[2 * i] = linha[2 * i] - dy / comprido * desvio;
                v[2 * i + 1] = linha[2 * i + 1] + dx / comprido * desvio;
            }
            Array.Copy(v, linha, 2 * k);
        }

        /// <summary>As linhas da Ribatejana. De longe andam lado a lado; de perto, só a nossa interessa.</summary>
        private void Linhas(Camada tela, Projecao p, Pose pose, double perto, int nossa)
        {
            float vezes = Tamanho(p), largura = vezes * (float)Math.Max(3.2, Math.Min(12, 8 * pose.Escala)), lado = vezes * (float)(4.2 * (1 - perto));
            float Lado(int i) => i == 0 ? 0 : (i % 2 == 0 ? 1 : -1) * lado * ((i + 1) / 2);
            // A luz da linha no chão: um halo fixo, só na nossa.
            for (int k = 0; k < 3; k++)
            {
                tela.Abrir(_m.Rotas[nossa].Cor, true, 0.055f);
                Linha(tela, p, _m.Rotas[nossa].Percurso, 0, largura * (6.4f - 1.8f * k), 400, 0);
                tela.Fechar();
            }
            tela.Abrir(Berma, true);
            for (int i = 0; i < _m.Rotas.Length; i++) if (perto < 1 || i == nossa) Linha(tela, p, _m.Rotas[i].Percurso, 0, largura + 5, 400, Lado(i));
            tela.Fechar();
            for (int k = _m.Rotas.Length; k > 0; k--)
            {
                int i = (nossa + k) % _m.Rotas.Length; // a nossa por fim, por cima das outras
                float opaca = i == nossa ? 1 : (float)(1 - perto);
                if (opaca <= 0) continue;
                tela.Abrir(_m.Rotas[i].Cor, true, opaca);
                Linha(tela, p, _m.Rotas[i].Percurso, 0, largura, 400, Lado(i));
                tela.Fechar();
            }
        }

        // ---------- Edifícios ----------

        private void Edificios(Tela tela, Projecao p, Pose pose)
        {
            // Crescem do chão quando a câmara chega: de longe não se veem nem custam nada.
            double cresce = Trajeto.Suave((pose.Escala - 0.16) / 0.4);
            if (cresce <= 0.02) return;
            _casas.Clear();
            foreach (var f in _m.Casas)
            {
                if (!p.PodeVerse(f.X, f.Y, f.Raio + f.Medida * (float)Relevo)) continue;
                p.Ver(f.X, f.Y, 0, out _, out _, out var z);
                if (z > p.Distancia * 4.6 || f.Raio * p.Foco / Math.Max(z, p.Perto) < 1.2) continue;
                _casas.Add(new Casa { F = f, Z = z });
            }
            _casas.Sort((a, b) => b.Z.CompareTo(a.Z));
            double sen = Math.Sin(pose.Rumo), cos = Math.Cos(pose.Rumo);
            double camX = pose.X - sen * Math.Sin(pose.Inclina) * p.Distancia, camY = pose.Y - cos * Math.Sin(pose.Inclina) * p.Distancia;
            Parallel.For(0, PartesDePredios, parte =>
            {
                int de = _casas.Count * parte / PartesDePredios, ate = _casas.Count * (parte + 1) / PartesDePredios;
                for (int i = de; i < ate; i++) Edificio(tela.Camadas[Predios + parte], p, _casas[i], cresce, sen, cos, camX, camY);
            });
        }

        private static void Edificio(Camada tela, Projecao p, Casa c, double cresce, double sen, double cos, double camX, double camY)
        {
            var pts = c.F.Pontos;
            int n = pts.Length / 2;
            if (tela.Extra.Length < 4 * n) tela.Extra = new float[4 * n + 64];
            var v = tela.Extra;
            float alto = (float)(c.F.Medida * Relevo * cresce);
            bool fora = false;
            for (int i = 0; i < n && !fora; i++)
            {
                p.Ver(pts[2 * i], pts[2 * i + 1], 0, out var x, out var y, out var z);
                p.Ver(pts[2 * i], pts[2 * i + 1], alto, out var tx, out var ty, out var tz);
                if (z <= p.Perto || tz <= p.Perto) { fora = true; break; }
                p.Ecra(x, y, z, out v[4 * i], out v[4 * i + 1]);
                p.Ecra(tx, ty, tz, out v[4 * i + 2], out v[4 * i + 3]);
            }
            if (fora) return;
            int nevoa = (int)(256 * Nevoa(c.Z / p.Distancia));
            // Duas faces, dois tons: é o que dá o relevo.
            for (int face = 0; face < 2; face++)
            {
                tela.Abrir(Tela.Misturar(face == 0 ? FaceEscura : FaceClara, Horizonte, nevoa));
                for (int i = 0; i < n; i++)
                {
                    int j = i + 1 == n ? 0 : i + 1;
                    double nx = pts[2 * j + 1] - pts[2 * i + 1], ny = pts[2 * i] - pts[2 * j];
                    if (nx * (camX - pts[2 * i]) + ny * (camY - pts[2 * i + 1]) <= 0) continue;
                    if ((nx * cos - ny * sen > 0) != (face == 1)) continue;
                    tela.Quadro(v[4 * i], v[4 * i + 1], v[4 * j], v[4 * j + 1], v[4 * j + 2], v[4 * j + 3], v[4 * i + 2], v[4 * i + 3]);
                }
                tela.Fechar();
            }
            tela.Abrir(Tela.Misturar(Telhado, Horizonte, nevoa));
            for (int i = 0; i < n; i++)
            {
                int j = i + 1 == n ? 0 : i + 1;
                tela.Aresta(v[4 * i + 2], v[4 * i + 3], v[4 * j + 2], v[4 * j + 3]);
            }
            tela.Fechar();
        }

        // ---------- Paragens, nomes e autocarros ----------

        private void Paragens(Camada tela, Projecao p, Pose pose, int largura, int altura, Extras extras)
        {
            var ocupado = new List<float[]>();
            bool Livre(float x, float y, float w, float h)
            {
                foreach (var o in ocupado) if (Math.Abs(o[0] - x) < (o[2] + w) / 2 && Math.Abs(o[1] - y) < (o[3] + h) / 2) return false;
                return true;
            }
            foreach (var a in extras.Autocarros)
                if (p.NoEcra(a.X, a.Y, out var x, out var y, out var z))
                {
                    double ve = (1 - Nevoa(1 / z)) * (1 - a.Apagado);
                    if (ve < 0.05) continue;
                    float e = Math.Max(0.55f, Math.Min(1, z));
                    _colados.Add(new Colado { S = a.Selo, X = x, Y = y, Escala = e, Opaca = (int)(256 * ve) });
                    ocupado.Add(new[] { x, y, a.Selo.Largura * e, a.Selo.Altura * e });
                }

            int quantos = _colados.Count;
            // Do lado esquerdo está o texto da página: nenhum nome passa para lá. (Conforme o mapa escurece, para não saltarem todos ao mesmo tempo.)
            double texto = pose.VeuEsquerda > 0 ? 0.6 * largura * Math.Min(1, pose.VeuEsquerda / 0.8) : double.MinValue;

            foreach (var s in _m.Rotas[extras.Linha].Paragens)
            {
                if (!p.NoEcra(s.X, s.Y, out var x, out var y, out var z) || x < -20 || x > largura + 20 || y < -20 || y > altura + 20) continue;
                double ve = 1 - Nevoa(1 / z);
                // O «P» da abertura não fica com o nome de uma vila por cima.
                if (extras.Marca != null && Math.Abs(s.X - extras.Marca.X) + Math.Abs(s.Y - extras.Marca.Y) < 2 * extras.Marca.Raio) ve *= 1 - extras.MarcaVe;
                if (ve < 0.05) continue;
                float r = Tamanho(p) * (float)Math.Max(3.2, Math.Min(9, 5.2 * z));
                tela.Abrir(Berma, false, (float)ve); tela.Bola(x, y, r + 2.5f); tela.Fechar();
                tela.Abrir(0xFFFFFF, false, (float)ve); tela.Bola(x, y, r); tela.Fechar();
                if (!_nomes.TryGetValue(s.Terra, out var nome)) continue;
                // Por cima da paragem; se estiver ocupado, à direita, por baixo ou à esquerda; depois, um pouco mais longe; senão, não se escreve.
                float dy = r + nome.Altura / 2f + 4, dx = r + nome.Largura / 2f + 6, folga = 0;
                foreach (var a in extras.Autocarros)
                    if (p.NoEcra(a.X, a.Y, out var bx, out var by, out _) && Math.Abs(bx - x) + Math.Abs(by - y) < 6) folga = a.Selo.Altura / 2f - r;
                float[][] sitios = { new[] { x, y - dy - folga }, new[] { x + dx + folga, y }, new[] { x, y + dy + folga }, new[] { x - dx - folga, y },
                    new[] { x, y - dy - 16 }, new[] { x, y + dy + 16 } };
                foreach (var l in sitios)
                {
                    if (l[0] - nome.Largura / 2f < texto || !Livre(l[0], l[1], nome.Largura, nome.Altura)) continue;
                    ocupado.Add(new[] { l[0], l[1], nome.Largura, (float)nome.Altura });
                    _colados.Add(new Colado { S = nome, X = l[0], Y = l[1], Escala = 1, Opaca = (int)(256 * ve) });
                    break;
                }
            }
            // De longe, também o fim das outras linhas.
            if (pose.Escala < 0.05)
                foreach (var r in _m.Rotas)
                    foreach (var s in new[] { r.Paragens[0], r.Paragens[r.Paragens.Length - 1] })
                    {
                        if (!_nomes.TryGetValue(s.Terra, out var nome) || !p.NoEcra(s.X, s.Y, out var x, out var y, out _)) continue;
                        float ny = y - nome.Altura / 2f - 8;
                        if (Array.Exists(_m.Rotas[extras.Linha].Paragens, q => q.Terra == s.Terra) || !Livre(x, ny, nome.Largura, nome.Altura)) continue;
                        ocupado.Add(new[] { x, ny, nome.Largura, (float)nome.Altura });
                        _colados.Add(new Colado { S = nome, X = x, Y = ny, Escala = 1, Opaca = 190 });
                    }
            // Os autocarros por cima dos nomes.
            var autocarros = _colados.GetRange(0, quantos);
            _colados.RemoveRange(0, quantos);
            _colados.AddRange(autocarros);
        }
    }
}

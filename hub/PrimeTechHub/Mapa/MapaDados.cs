using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace PrimeTechHub.Mapa
{
    /// <summary>Um polígono ou uma linha do mapa, em metros (x para leste, y para norte).</summary>
    public sealed class Forma
    {
        /// <summary>x0, y0, x1, y1…</summary>
        public float[] Pontos;
        public float X, Y, Raio;

        /// <summary>Edifícios: altura em metros. Estradas: largura em metros.</summary>
        public float Medida;

        internal void Medir()
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < Pontos.Length; i += 2)
            {
                x0 = Math.Min(x0, Pontos[i]); x1 = Math.Max(x1, Pontos[i]);
                y0 = Math.Min(y0, Pontos[i + 1]); y1 = Math.Max(y1, Pontos[i + 1]);
            }
            X = (x0 + x1) / 2;
            Y = (y0 + y1) / 2;
            Raio = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) / 2;
        }
    }

    /// <summary>Uma paragem no percurso de uma linha.</summary>
    public sealed class ParagemMapa
    {
        public string Nome;
        public double X, Y;

        /// <summary>A quantos metros do princípio da linha fica.</summary>
        public double Metros;

        /// <summary>A terra, sem o pormenor: "Benavente (Igreja)" → "Benavente".</summary>
        public string Terra => Nome.Split(new[] { " (" }, StringSplitOptions.None)[0];
    }

    /// <summary>Uma linha de autocarro, com o percurso verdadeiro pelas estradas.</summary>
    public sealed class Rota
    {
        public string Numero, Nome;
        public int Cor;
        public Forma Percurso;
        public ParagemMapa[] Paragens;
        private double[] _ate;

        internal void Medir()
        {
            var p = Percurso.Pontos;
            _ate = new double[p.Length / 2];
            for (int i = 1; i < _ate.Length; i++)
            {
                double dx = p[2 * i] - p[2 * i - 2], dy = p[2 * i + 1] - p[2 * i - 1];
                _ate[i] = _ate[i - 1] + Math.Sqrt(dx * dx + dy * dy);
            }
        }

        public double Comprimento => _ate[_ate.Length - 1];

        /// <summary>O sítio a <paramref name="metros"/> do princípio (fora da linha, fica na ponta).</summary>
        public void Em(double metros, out double x, out double y)
        {
            var p = Percurso.Pontos;
            if (!(metros > 0)) { x = p[0]; y = p[1]; return; }
            if (metros >= Comprimento) { x = p[p.Length - 2]; y = p[p.Length - 1]; return; }
            int i = Array.BinarySearch(_ate, metros);
            if (i < 0) i = ~i;
            if (i == 0) i = 1;
            double troco = _ate[i] - _ate[i - 1], t = troco > 0 ? (metros - _ate[i - 1]) / troco : 0;
            x = p[2 * i - 2] + (p[2 * i] - p[2 * i - 2]) * t;
            y = p[2 * i - 1] + (p[2 * i + 1] - p[2 * i - 1]) * t;
        }

        /// <summary>Para onde aponta a estrada (0 = norte, em radianos, a crescer para leste), visto numa janela de <paramref name="janela"/> metros.</summary>
        public double Rumo(double metros, int sentido, double janela)
        {
            Em(metros - janela, out var ax, out var ay);
            Em(metros + janela, out var bx, out var by);
            return Math.Atan2((bx - ax) * sentido, (by - ay) * sentido);
        }
    }

    /// <summary>O mapa que vai dentro do .exe (feito por hub/mapa/gerar.mjs a partir do OpenStreetMap).</summary>
    public sealed class MapaDados
    {
        public Rota[] Rotas;
        public Forma[] Agua, Ilhas, Rios, Verde, Urbano, Estradas, Ruas, Casas;

        /// <summary>A linha 901: as suas paragens são as páginas do Hub.</summary>
        public Rota Principal => Rotas[0];

        public static MapaDados Ler(Stream comprimido)
        {
            using (var z = new DeflateStream(comprimido, CompressionMode.Decompress))
            using (var mem = new MemoryStream())
            {
                z.CopyTo(mem);
                var r = new Leitor(mem.ToArray());
                if (r.Numero() != 1) throw new InvalidDataException("Mapa de outra versão.");
                var m = new MapaDados { Rotas = new Rota[r.Numero()] };
                for (int i = 0; i < m.Rotas.Length; i++)
                {
                    var rota = new Rota { Numero = r.Texto(), Nome = r.Texto(), Cor = r.Numero(), Paragens = new ParagemMapa[r.Numero()] };
                    for (int j = 0; j < rota.Paragens.Length; j++)
                        rota.Paragens[j] = new ParagemMapa { Nome = r.Texto(), X = r.ComSinal(), Y = r.ComSinal(), Metros = r.Numero() };
                    rota.Percurso = r.Forma();
                    rota.Medir();
                    m.Rotas[i] = rota;
                }
                m.Agua = r.Formas(); m.Ilhas = r.Formas(); m.Rios = r.Formas(); m.Verde = r.Formas();
                m.Urbano = r.Formas(); m.Estradas = r.Formas(); m.Ruas = r.Formas(); m.Casas = r.Formas();
                return m;
            }
        }

        /// <summary>Números de tamanho variável e pontos guardados pela diferença para o anterior: é o que torna o ficheiro pequeno.</summary>
        private sealed class Leitor
        {
            private readonly byte[] _b;
            private int _i;

            public Leitor(byte[] b) { _b = b; }

            public int Numero()
            {
                int n = 0, s = 0;
                for (; ; s += 7)
                {
                    byte b = _b[_i++];
                    n |= (b & 127) << s;
                    if (b < 128) return n;
                }
            }

            public int ComSinal()
            {
                int n = Numero();
                return (n >> 1 & int.MaxValue) ^ -(n & 1);
            }

            public string Texto()
            {
                int n = Numero();
                var t = Encoding.UTF8.GetString(_b, _i, n);
                _i += n;
                return t;
            }

            public Forma Forma()
            {
                var f = new Forma { Medida = Numero() / 10f, Pontos = new float[Numero() * 2] };
                int x = 0, y = 0;
                for (int i = 0; i < f.Pontos.Length; i += 2)
                {
                    x += ComSinal();
                    y += ComSinal();
                    f.Pontos[i] = x;
                    f.Pontos[i + 1] = y;
                }
                f.Medir();
                return f;
            }

            public Forma[] Formas()
            {
                var fs = new Forma[Numero()];
                for (int i = 0; i < fs.Length; i++) fs[i] = Forma();
                return fs;
            }
        }
    }
}

using System;

namespace PrimeTechHub.Mapa
{
    /// <summary>De onde se vê o mapa: para que sítio se olha, de que altura e com que inclinação.</summary>
    public struct Pose
    {
        /// <summary>O sítio do chão para onde se olha, em metros.</summary>
        public double X, Y;

        /// <summary>Pontos do ecrã por metro, nesse sítio, numa imagem com 1000 de altura (noutra, cresce com ela: vê-se sempre o mesmo).</summary>
        public double Escala;

        /// <summary>Para onde se está virado (radianos, 0 = norte) e a inclinação (0 = de cima).</summary>
        public double Rumo, Inclina;

        /// <summary>Em que parte do ecrã fica esse sítio (0 a 1).</summary>
        public double EcraX, EcraY;

        /// <summary>Quanto escurece o mapa por trás do texto: só do lado esquerdo, ou todo (0 a 1).</summary>
        public double VeuEsquerda, VeuTodo;

        /// <summary>A lente: 1 é a normal, menos vê mais largo (0, por preencher, vale 1).</summary>
        public double Lente;

        /// <summary>Entre duas poses. A escala anda por multiplicação, para o zoom parecer constante; o rumo vai pelo lado mais curto.</summary>
        public static Pose Entre(Pose a, Pose b, double t) => new Pose
        {
            X = a.X + (b.X - a.X) * t,
            Y = a.Y + (b.Y - a.Y) * t,
            Escala = Math.Exp(Math.Log(a.Escala) + (Math.Log(b.Escala) - Math.Log(a.Escala)) * t),
            Rumo = a.Rumo + Volta(a.Rumo, b.Rumo) * t,
            Inclina = a.Inclina + (b.Inclina - a.Inclina) * t,
            EcraX = a.EcraX + (b.EcraX - a.EcraX) * t,
            EcraY = a.EcraY + (b.EcraY - a.EcraY) * t,
            VeuEsquerda = a.VeuEsquerda + (b.VeuEsquerda - a.VeuEsquerda) * t,
            VeuTodo = a.VeuTodo + (b.VeuTodo - a.VeuTodo) * t,
            Lente = a.LenteCerta + (b.LenteCerta - a.LenteCerta) * t,
        };

        internal double LenteCerta => Lente > 0 ? Lente : 1;

        /// <summary>Quanto é preciso rodar de um rumo para o outro, pelo lado mais curto.</summary>
        public static double Volta(double de, double ate) => Math.Atan2(Math.Sin(ate - de), Math.Cos(ate - de));
    }

    /// <summary>A conta que passa um ponto do terreno (em metros) para o ecrã, com perspetiva.</summary>
    public struct Projecao
    {
        private readonly double _fx, _fy, _sen, _cos, _senI, _cosI, _cx, _cy;
        public readonly double Foco, Distancia, Perto;
        public readonly int Largura, Altura;

        public Projecao(Pose p, int largura, int altura)
        {
            Largura = largura;
            Altura = altura;
            _fx = p.X; _fy = p.Y;
            _sen = Math.Sin(p.Rumo); _cos = Math.Cos(p.Rumo);
            _senI = Math.Sin(p.Inclina); _cosI = Math.Cos(p.Inclina);
            _cx = p.EcraX * largura; _cy = p.EcraY * altura;
            Foco = altura * 1.05 * p.LenteCerta;
            Distancia = 1050 / p.Escala;
            Perto = Distancia * 0.1;
        }

        /// <summary>Do terreno para a frente da câmara: x para a direita, y para cima, z a afastar-se.</summary>
        public void Ver(double x, double y, double alto, out float vx, out float vy, out float vz)
        {
            double dx = x - _fx, dy = y - _fy;
            double u = dx * _cos - dy * _sen, v = dx * _sen + dy * _cos;
            vx = (float)u;
            vy = (float)(v * _cosI + alto * _senI);
            vz = (float)(Distancia + v * _senI - alto * _cosI);
        }

        /// <summary>Da frente da câmara para o ecrã (só para pontos com z maior do que <see cref="Perto"/>).</summary>
        public void Ecra(float vx, float vy, float vz, out float sx, out float sy)
        {
            sx = (float)(_cx + Foco * vx / vz);
            sy = (float)(_cy - Foco * vy / vz);
        }

        /// <summary>O ponto do ecrã onde aparece um sítio do terreno; falso se está atrás da câmara.</summary>
        public bool NoEcra(double x, double y, out float sx, out float sy, out float aumento)
        {
            Ver(x, y, 0, out var vx, out var vy, out var vz);
            sx = sy = aumento = 0;
            if (vz <= Perto) return false;
            Ecra(vx, vy, vz, out sx, out sy);
            aumento = (float)(Distancia / vz);
            return true;
        }

        /// <summary>A distância a que está o chão que se vê numa linha do ecrã, em vezes a distância ao centro (infinito acima do horizonte).</summary>
        public double Longe(double sy)
        {
            // sy = cy − f·(v·cosI)/(D + v·senI)  →  v  →  z
            double k = (_cy - sy) / Foco, den = _cosI - k * _senI;
            if (den <= 1e-6) return double.PositiveInfinity;
            double v = k * Distancia / den;
            return (Distancia + v * _senI) / Distancia;
        }

        /// <summary>O sítio do chão por baixo de um ponto do ecrã; falso acima do horizonte.</summary>
        public bool NoChao(double sx, double sy, out double x, out double y)
        {
            double longe = Longe(sy);
            x = y = 0;
            if (double.IsInfinity(longe)) return false;
            double z = longe * Distancia, u = (sx - _cx) * z / Foco, v = (_cy - sy) * z / Foco / _cosI;
            x = _fx + u * _cos + v * _sen;
            y = _fy - u * _sen + v * _cos;
            return true;
        }

        /// <summary>Se um círculo do terreno pode aparecer no ecrã (na dúvida, diz que sim).</summary>
        public bool PodeVerse(float x, float y, float raio)
        {
            Ver(x, y, 0, out var vx, out var vy, out var vz);
            double z = vz + raio;
            // Atrás da câmara, ou tão longe que a névoa já tapa tudo.
            if (z <= Perto || vz - raio > Distancia * Cena.FimDaNevoa) return false;
            double folga = raio * Foco / Math.Max(Perto, vz - raio) + 60;
            double zz = Math.Max(Perto, vz);
            double sx = _cx + Foco * vx / zz, sy = _cy - Foco * vy / zz;
            if (vz - raio <= Perto) return true;
            return sx + folga >= 0 && sx - folga <= Largura && sy + folga >= 0 && sy - folga <= Altura + folga * 0.5;
        }
    }
}

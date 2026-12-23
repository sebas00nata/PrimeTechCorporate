using System;

namespace PrimeTechHub.Mapa
{
    /// <summary>
    /// O caminho da câmara de uma página para outra. Entre paragens segue a estrada, afastando-se a meio para não passar tudo a correr;
    /// de e para a região, desce ou sobe em direção à paragem. Começa e acaba exatamente nas duas poses.
    /// </summary>
    public sealed class Trajeto
    {
        private readonly Pose _de, _ate;
        private readonly Rota _rota;
        private readonly double _metrosDe, _metrosAte, _escalaMeio;
        private readonly double[] _rumos;
        private readonly bool _desce;

        /// <summary>Quanto demora, em milissegundos.</summary>
        public double Duracao { get; }

        /// <param name="rota">A linha por onde se vai, ou null para ir a direito.</param>
        public Trajeto(Pose de, Pose ate, Rota rota = null, double metrosDe = 0, double metrosAte = 0)
        {
            _de = de;
            _ate = ate;
            _rota = rota;
            _metrosDe = metrosDe;
            _metrosAte = metrosAte;
            double metros = rota != null ? Math.Abs(metrosAte - metrosDe) : Math.Sqrt((ate.X - de.X) * (ate.X - de.X) + (ate.Y - de.Y) * (ate.Y - de.Y));
            _desce = rota == null && (de.Escala / ate.Escala < 0.5 || de.Escala / ate.Escala > 2);
            Duracao = _desce ? 1250 : 950 + 450 * Math.Min(1, metros / 30000);
            // A escala do meio é a que faz o chão passar a uma velocidade que ainda se segue com os olhos.
            double perto = Math.Min(de.Escala, ate.Escala);
            _escalaMeio = metros > 0 && !_desce ? Math.Min(perto, 3400 / metros) : perto;
            if (rota == null) return;
            _rumos = Rumos();
            // Uma volta grande (sair de um beco, por exemplo) precisa de mais tempo para não entontecer.
            double pico = 0;
            for (int i = 1; i < _rumos.Length; i++) pico = Math.Max(pico, Math.Abs(_rumos[i] - _rumos[i - 1]) * (_rumos.Length - 1));
            Duracao = Math.Min(1700, Math.Max(Duracao, pico / 0.19 * 1000 / 60));
        }

        /// <summary>Segue a estrada; senão, vai a direito (de e para a região).</summary>
        public bool PelaLinha => _rota != null;

        public int Sentido => _metrosAte >= _metrosDe ? 1 : -1;

        /// <summary>A pose no instante <paramref name="t"/> (0 a 1) e a quantos metros da linha vai o autocarro.</summary>
        public Pose Em(double t, out double metros)
        {
            t = Math.Max(0, Math.Min(1, t));
            double e = Macio(t);
            metros = _metrosDe + (_metrosAte - _metrosDe) * e;
            if (t == 0) return _de;
            if (t == 1) return _ate;
            var p = Pose.Entre(_de, _ate, e);
            // Em movimento não há texto para ler: vê-se o mapa todo.
            double claro = 1 - Planalto(t);
            p.VeuEsquerda *= claro;
            p.VeuTodo *= claro;

            if (_rota == null)
            {
                if (!_desce)
                {
                    // De um autocarro para outro: sobe, passa por cima da região e desce.
                    p.Escala = Math.Exp(Math.Log(p.Escala) + (Math.Log(_escalaMeio) - Math.Log(p.Escala)) * Planalto(t));
                    p.Inclina -= 0.25 * Planalto(t);
                }
                else
                {
                    // A aproximar-se muito, o destino tem de ficar sempre à vista: o centro anda ao ritmo do zoom.
                    double razao = _de.Escala / _ate.Escala;
                    double u = (1 - _de.Escala / p.Escala) / (1 - razao);
                    p.X = _de.X + (_ate.X - _de.X) * u;
                    p.Y = _de.Y + (_ate.Y - _de.Y) * u;
                }
                return p;
            }

            double longe = Planalto(t);
            p.Escala = Math.Exp(Math.Log(p.Escala) + (Math.Log(_escalaMeio) - Math.Log(p.Escala)) * longe);
            p.Inclina -= 0.12 * longe;
            _rota.Em(metros, out var x, out var y);
            _rota.Em(_metrosDe, out var x0, out var y0);
            _rota.Em(_metrosAte, out var x1, out var y1);
            p.X = x + (_de.X - x0) * (1 - e) + (_ate.X - x1) * e;
            p.Y = y + (_de.Y - y0) * (1 - e) + (_ate.Y - y1) * e;
            double onde = t * (_rumos.Length - 1);
            int i = Math.Min(_rumos.Length - 2, (int)onde);
            p.Rumo = _rumos[i] + (_rumos[i + 1] - _rumos[i]) * (onde - i);
            return p;
        }

        /// <summary>
        /// Para onde a câmara está virada ao longo da viagem. Calcula-se tudo antes, seguido, porque um ângulo que passa de +180° para −180°
        /// a meio de uma mistura fazia a câmara dar uma volta de repente.
        /// </summary>
        private double[] Rumos()
        {
            const int n = 121;
            var estrada = new double[n];
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / (n - 1), e = Macio(t), longe = Planalto(t);
                double escala = Pose.Entre(_de, _ate, e).Escala;
                escala = Math.Exp(Math.Log(escala) + (Math.Log(_escalaMeio) - Math.Log(escala)) * longe);
                double r = _rota.Rumo(_metrosDe + (_metrosAte - _metrosDe) * e, Sentido, Math.Max(900, 2 * Janela(escala)));
                double antes = i == 0 ? _de.Rumo : estrada[i - 1];
                estrada[i] = antes + Pose.Volta(antes, r);
            }
            double fim = estrada[n - 1] + Pose.Volta(estrada[n - 1], _ate.Rumo);
            var rumos = new double[n];
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / (n - 1);
                double r = _de.Rumo + (estrada[i] - _de.Rumo) * Suave(t / 0.5);
                rumos[i] = r + (fim - r) * Suave((t - 0.5) / 0.5);
            }
            // As curvas da estrada chegam alisadas; as pontas ficam onde estavam.
            for (int volta = 0; volta < 4; volta++)
            {
                var antes = (double[])rumos.Clone();
                for (int i = 1; i < n - 1; i++)
                {
                    int k = Math.Min(18, Math.Min(i, n - 1 - i));
                    double soma = 0;
                    for (int j = i - k; j <= i + k; j++) soma += antes[j];
                    rumos[i] = soma / (2 * k + 1);
                }
            }
            return rumos;
        }

        /// <summary>Em quantos metros de estrada se mede o rumo: quanto mais de longe, mais, para a câmara não abanar em cada curva.</summary>
        public static double Janela(double escala) => Math.Max(90, Math.Min(6000, 420 / escala));

        private static double Macio(double t) => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
        internal static double Suave(double t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }

        /// <summary>Sobe até ao meio, fica lá em cima e desce.</summary>
        private static double Planalto(double t) => Suave(t / 0.42) * Suave((1 - t) / 0.42);
    }
}

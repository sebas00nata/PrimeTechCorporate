using System;

namespace PrimeTechHub.Mapa
{
    /// <summary>Onde fica cada página no mapa: a ordem do menu é a ordem das paragens da linha 901.</summary>
    public static class Paginas
    {
        private static readonly string[] Ordem = { "inicio", "Sites", "App", "Base de dados", "Apresentação e guiões", "videos", "Documentação", "Empresa", "equipa", "glossario" };

        /// <summary>A 901 tem dez paragens e são todas usadas: «A minha conta» fica na da Equipa.</summary>
        public static int Indice(string pagina) => Array.IndexOf(Ordem, pagina == "conta" ? "equipa" : pagina);

        /// <summary>A região toda, com as cinco linhas à vista à direita do texto.</summary>
        public static Pose Regiao(MapaDados m, bool aoLado)
        {
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var r in m.Rotas)
            {
                var f = r.Percurso;
                for (int i = 0; i < f.Pontos.Length; i += 2)
                {
                    x0 = Math.Min(x0, f.Pontos[i]); x1 = Math.Max(x1, f.Pontos[i]);
                    y0 = Math.Min(y0, f.Pontos[i + 1]); y1 = Math.Max(y1, f.Pontos[i + 1]);
                }
            }
            return new Pose
            {
                X = (x0 + x1) / 2, Y = (y0 + y1) / 2 - 4500, Escala = 0.0125, Rumo = 0.72, Inclina = 0.62,
                EcraX = aoLado ? 0.75 : 0.5, EcraY = 0.4, VeuEsquerda = aoLado ? 0.8 : 0, VeuTodo = aoLado ? 0 : 0.8,
            };
        }

        /// <summary>Parado numa paragem, virado para onde a estrada segue.</summary>
        /// <param name="aberta">A página deixa o mapa à vista do lado direito; senão ocupa a largura toda e o mapa fica escuro por trás.</param>
        public static Pose Paragem(Rota r, int indice, int sentido, bool aberta) => Sitio(r, r.Paragens[indice].Metros, sentido, aberta, 1.15);

        /// <summary>Junto de um sítio qualquer de uma linha (por exemplo, um autocarro na estrada).</summary>
        public static Pose Sitio(Rota r, double metros, int sentido, bool aberta, double escala)
        {
            r.Em(metros, out var x, out var y);
            double rumo = r.Rumo(metros, sentido, Trajeto.Janela(escala)), frente = 0;
            // Numa paragem sem saída o autocarro volta pela mesma estrada: a câmara vira-se para onde ela está.
            for (int k = -4; k <= 4; k++)
            {
                r.Em(metros + k * 160 / escala, out var ax, out var ay);
                frente += (ax - x) * Math.Sin(rumo) + (ay - y) * Math.Cos(rumo);
            }
            if (frente < -300 / escala) rumo += Math.PI;
            return new Pose
            {
                X = x, Y = y, Escala = escala, Rumo = rumo, Inclina = 1.02,
                EcraX = aberta ? 0.8 : 0.5, EcraY = 0.66, VeuEsquerda = aberta ? 0.86 : 0, VeuTodo = aberta ? 0 : 0.8,
            };
        }
    }
}

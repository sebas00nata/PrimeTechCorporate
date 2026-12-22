using System;
using System.Collections.Generic;

namespace PrimeTechHub.Mapa
{
    /// <summary>
    /// A abertura do Hub: o «P» que se acabou de pintar no ecrã está afinal pousado no terreno, como uma estrada. A câmara aproxima-se dele
    /// e depois sobe e inclina-se até se ver a região toda, exatamente como fica no Início.
    /// </summary>
    public sealed class Abertura
    {
        public const double Duracao = 2100;
        private const double Escala = 0.14, Mergulho = 4.6;

        private readonly Trajeto _sobe;
        private readonly Forma _marca;

        /// <param name="p">A caixa do «P» no ecrã: o centro (0 a 1, na imagem) e o lado, em pontos.</param>
        /// <param name="regiao">A pose do Início, já passada para a imagem toda (ver <see cref="NaImagemToda"/>).</param>
        public Abertura(MapaDados m, Pose regiao, double centroX, double centroY, double lado, int altura)
        {
            // Pousado ao pé de Samora Correia, de onde a empresa é.
            var r = m.Principal;
            r.Em(r.Paragens[6].Metros, out var x, out var y);
            double metros = lado / (Escala * altura / 1000);
            _marca = Desenho(x, y, metros);
            _sobe = new Trajeto(new Pose { X = x, Y = y, Escala = Escala, EcraX = centroX, EcraY = centroY, Lente = 1 }, regiao);
        }

        public Pose Em(double t, Extras extras)
        {
            var p = _sobe.Em(t, out _);
            p.Escala *= Math.Exp(Math.Log(Mergulho) * Trajeto.Suave(t / 0.34) * (1 - Trajeto.Suave((t - 0.34) / 0.4)));
            extras.Marca = _marca;
            extras.MarcaVe = 1 - Trajeto.Suave((t - 0.6) / 0.25);
            return p;
        }

        /// <summary>A mesma vista, desenhada na janela toda em vez de só na zona da página: cada sítio do mapa fica no mesmo ponto do ecrã.</summary>
        public static Pose NaImagemToda(Pose p, double zonaX, double zonaY, double zonaLargura, double zonaAltura, double largura, double altura)
        {
            p.EcraX = (zonaX + p.EcraX * zonaLargura) / largura;
            p.EcraY = (zonaY + p.EcraY * zonaAltura) / altura;
            p.Lente = zonaAltura / altura;
            return p;
        }

        /// <summary>O traço do logótipo (o mesmo de Ui/MarcaP.cs, na grelha de 1024), no terreno.</summary>
        private static Forma Desenho(double x, double y, double lado)
        {
            var pontos = new List<float>();
            void Ponto(double gx, double gy) { pontos.Add((float)(x + (gx - 512) / 1024 * lado)); pontos.Add((float)(y - (gy - 512) / 1024 * lado)); }
            void Curva(double cx, double cy, double de, double ate)
            {
                for (int i = 0; i <= 12; i++) { double a = (de + (ate - de) * i / 12) * Math.PI / 180; Ponto(cx + 142 * Math.Cos(a), cy + 142 * Math.Sin(a)); }
            }
            Ponto(288, 863);
            Curva(430, 367, 180, 270);
            Curva(594, 367, 270, 360);
            Curva(594, 465, 0, 90);
            Ponto(480, 607);
            var f = new Forma { Pontos = pontos.ToArray(), Medida = (float)(160 * lado / 1024) };
            f.Medir();
            return f;
        }
    }
}

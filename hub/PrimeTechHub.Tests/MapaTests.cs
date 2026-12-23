using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrimeTechHub.Core;
using PrimeTechHub.Mapa;
using Xunit;

namespace PrimeTechHub.Tests
{
    public class MapaTests
    {
        private static readonly Lazy<MapaDados> _mapa = new Lazy<MapaDados>(() =>
        {
            using (var s = typeof(MapaTests).Assembly.GetManifestResourceStream("mapa.bin")) return MapaDados.Ler(s);
        });

        private static MapaDados Mapa => _mapa.Value;

        // ---------- Dados ----------

        [Fact]
        public void Mapa_TemAsCincoLinhasEAsParagensPorOrdem()
        {
            Assert.Equal(new[] { "901", "902", "903", "919", "942" }, Mapa.Rotas.Select(r => r.Numero));
            Assert.Equal(new[] { "Coruche", "Fajarda", "Várzea Fresca", "Foros de Salvaterra", "Salvaterra de Magos", "Benavente", "Samora Correia", "Porto Alto", "Vila Franca de Xira", "Lisboa" },
                Mapa.Principal.Paragens.Select(p => p.Terra));
            foreach (var r in Mapa.Rotas)
            {
                Assert.Equal(r.Paragens.OrderBy(p => p.Metros).Select(p => p.Nome), r.Paragens.Select(p => p.Nome));
                Assert.All(r.Paragens, p =>
                {
                    r.Em(p.Metros, out var x, out var y);
                    Assert.True(Math.Abs(x - p.X) + Math.Abs(y - p.Y) < 12, r.Numero + " " + p.Nome + ": paragem fora da estrada");
                });
            }
            Assert.InRange(Mapa.Principal.Comprimento, 70000, 95000);
        }

        [Fact]
        public void Mapa_TemEdificiosERuasJuntoDeCadaPagina()
        {
            foreach (var p in Mapa.Principal.Paragens)
            {
                bool Perto(Forma f) => Math.Abs(f.X - p.X) + Math.Abs(f.Y - p.Y) < 1500;
                Assert.True(Mapa.Ruas.Count(Perto) >= 5, p.Nome + ": poucas ruas");
                Assert.True(Mapa.Casas.Count(Perto) >= 3, p.Nome + ": poucos edifícios");
            }
            Assert.All(Mapa.Casas, c => Assert.InRange(c.Medida, 1, 60));
        }

        [Fact]
        public void Horarios_TodasAsParagensExistemNoMapa()
        {
            // Um nome diferente nos dois lados fazia desaparecer o autocarro.
            var d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "base-dados"))) d = d.Parent;
            var h = Horario.LerDe(d.FullName);
            for (var t = new DateTime(2026, 11, 16); t < new DateTime(2026, 11, 23); t = t.AddMinutes(10))
                foreach (var a in h.NaEstrada(t))
                {
                    var r = Mapa.Rotas.Single(x => x.Numero == a.Linha);
                    Assert.Contains(r.Paragens, p => p.Nome == a.Ultima);
                    Assert.Contains(r.Paragens, p => p.Nome == a.Proxima);
                }
        }

        // ---------- Câmara ----------

        private static Pose Uma(double inclina = 0.95) => new Pose { X = 1200, Y = -800, Escala = 0.4, Rumo = 1.1, Inclina = inclina, EcraX = 0.7, EcraY = 0.6 };

        [Fact]
        public void Projetar_ONossoSitioFicaOndeSePediu()
        {
            Assert.True(new Projecao(Uma(), 1600, 1000).NoEcra(1200, -800, out var x, out var y, out var z));
            Assert.Equal(1120, x, 1);
            Assert.Equal(600, y, 1);
            Assert.Equal(1, z, 4);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.6)]
        [InlineData(1.1)]
        public void Projetar_EVoltarDaOMesmoSitio(double inclina)
        {
            var p = new Projecao(Uma(inclina), 1600, 1000);
            foreach (var (sx, sy) in new[] { (100.0, 900.0), (1500, 700), (800, 420) })
            {
                Assert.True(p.NoChao(sx, sy, out var x, out var y));
                Assert.True(p.NoEcra(x, y, out var ax, out var ay, out _));
                Assert.Equal(sx, ax, 0);
                Assert.Equal(sy, ay, 0);
            }
        }

        [Fact]
        public void Projetar_ComRumoParaLeste_OLesteFicaEmCima()
        {
            var pose = Uma(0);
            pose.Rumo = Math.PI / 2;
            var p = new Projecao(pose, 1600, 1000);
            p.NoEcra(1300, -800, out var x, out var y, out _);
            Assert.Equal(1120, x, 0);
            Assert.Equal(560, y, 0); // 100 m para leste = 40 pontos para cima
        }

        // ---------- Pintar ----------

        private static Tela Branca(int l, int a, int faixas, Action<Camada> formas)
        {
            var t = new Tela { Faixas = faixas };
            t.Comecar(l, a);
            formas(t.Camadas[0]);
            t.Pintar(new int[a], new int[a], 0);
            return t;
        }

        private static double Area(Tela t) => t.Pontos.Sum(c => (c & 255) / 255.0);

        [Fact]
        public void Pintar_QuadradoTemAAreaCertaEOContornoSuave()
        {
            var t = Branca(40, 40, 1, x => { x.Abrir(0xFFFFFF); x.Quadro(10.5f, 10, 20.5f, 10, 20.5f, 20, 10.5f, 20); x.Fechar(); });
            Assert.InRange(Area(t), 98.5, 101);
            Assert.InRange(t.Pontos[15 * 40 + 10] & 255, 120, 135); // meio ponto tapado
            Assert.Equal(0xFFFFFF, t.Pontos[15 * 40 + 15]);
            Assert.Equal(0, t.Pontos[15 * 40 + 22]);
        }

        [Fact]
        public void Pintar_PecasSobrepostasJuntamSe()
        {
            // Uma linha dobrada passa por cima de si própria: não pode abrir buracos.
            var t = Branca(60, 60, 1, x => { x.Abrir(0xFFFFFF); x.Troco(10, 30, 5, 50, 30, 5); x.Bola(50, 30, 5); x.Troco(50, 30, 5, 10, 31, 5); x.Fechar(); });
            for (int i = 12; i < 48; i++) Assert.Equal(0xFFFFFF, t.Pontos[30 * 60 + i]);
        }

        [Fact]
        public void Pintar_ForaDoEcraNaoRebentaNemDeixaRestos()
        {
            var t = Branca(50, 50, 4, x =>
            {
                x.Abrir(0xFFFFFF);
                x.Quadro(-1e7f, -1e7f, -10, -1e7f, -10, 1e7f, -1e7f, 1e7f); // toda à esquerda
                x.Quadro(60, -100, 900, -100, 900, 900, 60, 900);           // toda à direita
                x.Aresta(float.NaN, 0, 3, 4);
                x.Fechar();
            });
            Assert.All(t.Pontos, c => Assert.Equal(0, c));
        }

        [Fact]
        public void Desenhar_EIgualComUmOuVariosNucleos()
        {
            var cena = new Cena(Mapa, null, null);
            var pose = Paginas.Paragem(Mapa.Principal, 6, 1, true);
            var a = new Tela(Cena.Camadas) { Faixas = 1 };
            var b = new Tela(Cena.Camadas) { Faixas = 7 };
            cena.Desenhar(a, pose, 640, 400, new Extras());
            var umA = (int[])a.Pontos.Clone();
            cena.Desenhar(b, pose, 640, 400, new Extras());
            int diferentes = umA.Zip(b.Pontos, (x, y) => Math.Abs((x & 255) - (y & 255)) > 3 ? 1 : 0).Sum();
            Assert.True(diferentes < 40, diferentes + " pontos diferentes");
            Assert.True(umA.Distinct().Count() > 50, "a imagem está quase vazia");
        }

        [Fact]
        public void Desenhar_TodasAsPoses_SemRebentar()
        {
            var cena = new Cena(Mapa, null, null);
            var tela = new Tela(Cena.Camadas);
            var regiao = Paginas.Regiao(Mapa, true);
            for (int i = 1; i < 10; i++)
            {
                var ate = Paginas.Paragem(Mapa.Principal, i, i % 2 == 0 ? 1 : -1, i % 3 == 0);
                var t = new Trajeto(regiao, ate);
                for (int k = 0; k <= 10; k++) cena.Desenhar(tela, t.Em(k / 10.0, out _), 320, 200, new Extras());
            }
            // Muito perto, muito inclinado e virado para trás: há sempre estradas a passar por trás da câmara.
            for (double r = 0; r < 6.3; r += 0.7)
                cena.Desenhar(tela, new Pose { X = 0, Y = 0, Escala = 4, Rumo = r, Inclina = 1.25, EcraX = 0.5, EcraY = 0.9 }, 320, 200, new Extras());
        }

        // ---------- Viagem ----------

        private static void Iguais(Pose a, Pose b)
        {
            Assert.Equal(a.X, b.X, 6); Assert.Equal(a.Y, b.Y, 6); Assert.Equal(a.Escala, b.Escala, 9);
            Assert.Equal(a.Rumo, b.Rumo, 9); Assert.Equal(a.Inclina, b.Inclina, 9); Assert.Equal(a.VeuEsquerda, b.VeuEsquerda, 9);
        }

        [Fact]
        public void Viagem_ComecaEAcabaExatamenteNasDuasPoses()
        {
            var r = Mapa.Principal;
            var de = Paginas.Paragem(r, 7, 1, false);
            var ate = Paginas.Paragem(r, 2, -1, true);
            var t = new Trajeto(de, ate, r, r.Paragens[7].Metros, r.Paragens[2].Metros);
            Iguais(de, t.Em(0, out var m0));
            Iguais(ate, t.Em(1, out var m1));
            Assert.Equal(r.Paragens[7].Metros, m0, 6);
            Assert.Equal(r.Paragens[2].Metros, m1, 6);
            Assert.Equal(-1, t.Sentido);
        }

        [Fact]
        public void Viagem_NuncaDaSaltos_EODestinoFicaAVista()
        {
            var r = Mapa.Principal;
            var viagens = new List<Trajeto>();
            for (int a = 1; a < 10; a++)
                for (int b = 1; b < 10; b++)
                    if (a != b) viagens.Add(new Trajeto(Paginas.Paragem(r, a, 1, false), Paginas.Paragem(r, b, Math.Sign(b - a), true), r, r.Paragens[a].Metros, r.Paragens[b].Metros));
            for (int a = 1; a < 10; a++)
            {
                viagens.Add(new Trajeto(Paginas.Regiao(Mapa, true), Paginas.Paragem(r, a, 1, false)));
                viagens.Add(new Trajeto(Paginas.Paragem(r, a, 1, false), Paginas.Regiao(Mapa, true)));
            }
            // De um autocarro para outro, noutra linha: sem estrada que os ligue.
            for (int a = 0; a < 5; a++)
                for (int b = 0; b < 5; b++)
                    if (a != b) viagens.Add(new Trajeto(Paginas.Sitio(Mapa.Rotas[a], Mapa.Rotas[a].Comprimento * 0.8, 1, true, 0.5), Paginas.Sitio(Mapa.Rotas[b], Mapa.Rotas[b].Comprimento * 0.1, -1, true, 0.5)));
            foreach (var t in viagens)
            {
                Assert.InRange(t.Duracao, 900, 1700);
                int n = (int)(t.Duracao / 1000 * 60);
                var antes = t.Em(0, out _);
                for (int i = 1; i <= n; i++)
                {
                    var agora = t.Em((double)i / n, out _);
                    var p = new Projecao(antes, 1600, 1000);
                    Assert.True(p.NoEcra(agora.X, agora.Y, out var x, out var y, out _), "o centro passou para trás da câmara");
                    double salto = Math.Sqrt(Math.Pow(x - antes.EcraX * 1600, 2) + Math.Pow(y - antes.EcraY * 1000, 2));
                    Assert.True(salto < 330, "o chão saltou " + salto.ToString("0") + " pontos numa imagem");
                    Assert.True(Math.Abs(Pose.Volta(antes.Rumo, agora.Rumo)) < 0.22, "a câmara rodou de repente: " + Pose.Volta(antes.Rumo, agora.Rumo));
                    Assert.InRange(agora.Escala / antes.Escala, 0.75, 1.34);
                    antes = agora;
                }
            }
        }

        /// <summary>A descer da região para uma paragem (ou a subir dela), a paragem nunca sai do ecrã: senão via-se passar chão sem saber para onde se vai.</summary>
        [Fact]
        public void ViagemDaRegiao_AParagemVeSeSempre()
        {
            var r = Mapa.Principal;
            for (int k = 1; k < 10; k++)
            {
                Pose regiao = Paginas.Regiao(Mapa, true), paragem = Paginas.Paragem(r, k, 1, true);
                foreach (var t in new[] { new Trajeto(regiao, paragem), new Trajeto(paragem, regiao) })
                    for (int i = 0; i <= 60; i++)
                    {
                        Assert.True(new Projecao(t.Em(i / 60.0, out _), 1600, 1000).NoEcra(paragem.X, paragem.Y, out var x, out var y, out _));
                        Assert.True(x > 0 && x < 1600 && y > 0 && y < 1000, $"{r.Paragens[k].Nome} fora do ecrã a {i}/60: {x:0}, {y:0}");
                    }
            }
        }

        /// <summary>Quando a página ocupa a largura toda (procura, ficha, Equipa), o mapa escurece todo por trás do texto; senão, só do lado dele.</summary>
        [Fact]
        public void PaginaLarga_OMapaEscureceTodo()
        {
            foreach (var larga in new[] { Paginas.Regiao(Mapa, false), Paginas.Paragem(Mapa.Principal, 7, 1, false) }) Assert.True(larga.VeuTodo >= 0.8);
            foreach (var aoLado in new[] { Paginas.Regiao(Mapa, true), Paginas.Paragem(Mapa.Principal, 7, 1, true) }) Assert.True(aoLado.VeuTodo == 0 && aoLado.VeuEsquerda >= 0.8);
        }

        /// <summary>No Início, com autocarros parados em qualquer sítio à volta, o nome de Vila Franca de Xira vê-se sempre e nunca passa para cima do texto.</summary>
        [Fact]
        public void NomesDoMapa_NaoPassamParaCimaDoTexto()
        {
            const int W = 1590, H = 1009;
            var r = Mapa.Principal;
            var nomes = r.Paragens.Select(p => p.Terra).Distinct().ToDictionary(t => t, t => new Selo(new int[t.Length * 8 * 26], t.Length * 8, 26));
            var cena = new Cena(Mapa, nomes, null);
            var tela = new Tela(Cena.Camadas);
            var autocarro = new Selo(new int[34 * 34], 34, 34);
            double vila = r.Paragens[8].Metros;
            for (int m = -6000; m <= 6000; m += 500)
            {
                var extras = new Extras();
                foreach (var onde in new[] { vila + m, vila - 2500 })
                {
                    r.Em(onde, out var x, out var y);
                    extras.Autocarros.Add(new AutocarroNoMapa { X = x, Y = y, Selo = autocarro });
                }
                cena.Desenhar(tela, Paginas.Regiao(Mapa, true), W, H, extras);
                Assert.True(cena.OndeFicou(nomes["Vila Franca de Xira"]).HasValue, m + " m: o nome desapareceu");
                foreach (var n in nomes)
                    if (cena.OndeFicou(n.Value) is (float, float) c) Assert.True(c.Item1 - n.Value.Largura / 2f >= 0.6 * W, m + " m: «" + n.Key + "» começa em " + (c.Item1 - n.Value.Largura / 2f));
            }
        }

        [Fact]
        public void Paginas_CadaUmaTemASuaParagem()
        {
            Assert.Equal(0, Paginas.Indice("inicio"));
            Assert.Equal(1, Paginas.Indice("Sites"));
            Assert.Equal(Paginas.Indice("equipa"), Paginas.Indice("conta"));
            Assert.Equal(Mapa.Principal.Paragens.Length - 1, Paginas.Indice("glossario"));
            Assert.Equal(-1, Paginas.Indice("outra"));
        }

        /// <summary>A abertura começa com o «P» do terreno por cima do que se pintou no ecrã e acaba na vista do Início.</summary>
        [Fact]
        public void AAberturaComecaNoPEAcabaNaRegiao()
        {
            const int W = 1920, H = 1080;
            var zona = Paginas.Regiao(Mapa, true);
            var fim = Abertura.NaImagemToda(zona, 330, 71, 1590, 1009, W, H);
            var a = new Abertura(Mapa, fim, 0.5, 0.42, 57.5, H);

            var extras = new Extras();
            var p = new Projecao(a.Em(0, extras), W, H);
            Assert.Equal(1, extras.MarcaVe);
            var pts = extras.Marca.Pontos;
            // O pé do «P» está em (288, 863) na grelha de 1024.
            Assert.True(p.NoEcra(pts[0], pts[1], out var x, out var y, out _));
            Assert.InRange(x, 0.5 * W + (288 - 512) / 1024.0 * 57.5 - 0.5, 0.5 * W + (288 - 512) / 1024.0 * 57.5 + 0.5);
            Assert.InRange(y, 0.42 * H + (863 - 512) / 1024.0 * 57.5 - 0.5, 0.42 * H + (863 - 512) / 1024.0 * 57.5 + 0.5);

            var depois = new Extras();
            var grande = new Projecao(a.Em(1, depois), W, H);
            Assert.Equal(0, depois.MarcaVe);
            // No fim, cada paragem está no mesmo ponto do ecrã que no fundo do Início.
            var pequena = new Projecao(zona, 1590, 1009);
            foreach (var s in Mapa.Rotas.SelectMany(r => r.Paragens))
            {
                Assert.True(grande.NoEcra(s.X, s.Y, out var gx, out var gy, out _) & pequena.NoEcra(s.X, s.Y, out var qx, out var qy, out _));
                Assert.InRange(gx - (qx + 330), -0.6, 0.6);
                Assert.InRange(gy - (qy + 71), -0.6, 0.6);
            }
        }
    }
}

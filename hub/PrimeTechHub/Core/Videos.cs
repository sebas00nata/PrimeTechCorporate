using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PrimeTechHub.Core
{
    /// <summary>Um vídeo promocional do BussTrack, com os ficheiros já encontrados nesta cópia do projeto.</summary>
    public sealed class Video
    {
        public string Id { get; internal set; }
        public string Nome { get; internal set; }
        /// <summary>O que se vê, numa frase.</summary>
        public string Frase { get; internal set; }
        public int Segundos { get; internal set; }
        /// <summary>Toca na horizontal, que enche o monitor e o projetor. Os outros são ao alto, como num telemóvel.</summary>
        public bool Horizontal { get; internal set; }
        public string Mp4 { get; internal set; }
        /// <summary>A capa ao alto (9:16). Todos têm.</summary>
        public string Capa { get; internal set; }
        /// <summary>A capa 16:9 dos horizontais; null nos outros.</summary>
        public string CapaLarga { get; internal set; }
    }

    /// <summary>
    /// Os vídeos da aba Vídeos (hub/videos/busstrack). As cópias fazem-se com documentacao/videos-promocionais/para-hub.mjs.
    /// </summary>
    public static class Videos
    {
        private const string Comercial = "treze-minutos";

        private static readonly (string Id, string Nome, string Frase, int Segundos, bool Horizontal)[] Todos =
        {
            (Comercial, "Treze minutos", "O comercial: a estrada está vazia, mas o autocarro já vem a caminho.", 36, true),
            ("a-corrida", "A corrida", "Três maneiras de perder o autocarro e uma de o apanhar.", 20, false),
            ("o-produto", "O produto", "A app em 3D, com os ecrãs verdadeiros.", 20, true),
            ("um-dia-na-leziria", "Um dia na lezíria", "Da madrugada à meia-noite, contado pelas horas dos autocarros.", 20, false),
            ("o-papel", "O papel", "A tabela cheia de letras, riscada até sobrar o autocarro certo.", 18, false),
            ("a-conversa", "A conversa", "O grupo tenta adivinhar as horas do 901 até alguém abrir a app.", 18, false),
            ("cinco-linhas", "Cinco linhas", "901, 903, 902, 919 e 942, com os percursos verdadeiros.", 15, false),
            ("sem-rede", "Sem rede", "Cai a rede, ficam os horários.", 12, false),
            ("os-numeros", "Os números", "O que 97 pessoas responderam ao nosso questionário.", 15, true),
            ("feito-ca", "Feito cá", "Quem faz o BussTrack e porquê.", 18, true),
            ("a-seguir", "A seguir", "O autocarro no mapa em tempo real, ainda em desenvolvimento.", 15, false),
        };

        // Os vídeos que cada página do Hub mostra, por esta ordem (o nome é o do separador).
        private static readonly Dictionary<string, string[]> Paginas = new Dictionary<string, string[]>
        {
            ["inicio"] = new[] { "a-corrida", "o-papel", "um-dia-na-leziria" },
            ["App"] = new[] { "o-produto", "sem-rede", "a-seguir" },
            ["Apresentação e guiões"] = new[] { "os-numeros" },
            ["Empresa"] = new[] { "feito-ca" },
        };

        /// <summary>Os vídeos que existem nesta cópia. Sem o ficheiro ou sem a capa, o vídeo não entra na lista.</summary>
        public static List<Video> Ler(string raiz)
        {
            var pasta = Path.Combine(raiz, "hub", "videos", "busstrack");
            string Ficheiro(string nome) { var c = Path.Combine(pasta, nome); return File.Exists(c) ? c : null; }
            return Todos.Select(t => new Video
            {
                Id = t.Id, Nome = t.Nome, Frase = t.Frase, Segundos = t.Segundos, Horizontal = t.Horizontal,
                Mp4 = Ficheiro(t.Id + ".mp4"),
                Capa = Ficheiro(t.Id + ".jpg"),
                CapaLarga = t.Horizontal ? Ficheiro(t.Id + "-larga.jpg") : null,
            }).Where(v => v.Mp4 != null && v.Capa != null).ToList();
        }

        /// <summary>Só quem entrou com uma conta CEO vê os vídeos; para os outros é como se não existissem.</summary>
        public static List<Video> Para(List<Video> todos, bool ceo) => ceo ? todos : new List<Video>();

        /// <summary>O comercial, que abre a página Vídeos em destaque; null se esta cópia não o tiver.</summary>
        public static Video Destaque(IEnumerable<Video> lista) => lista.FirstOrDefault(v => v.Id == Comercial);

        /// <summary>Os vídeos de uma página do Hub (vazio se não tiver nenhum).</summary>
        public static List<Video> Da(IEnumerable<Video> lista, string pagina) =>
            Paginas.TryGetValue(pagina ?? "", out var ids)
                ? ids.Select(id => lista.FirstOrDefault(v => v.Id == id)).Where(v => v != null).ToList()
                : new List<Video>();

        /// <summary>O vídeo antes (-1) ou depois (1) deste; null nas pontas.</summary>
        public static Video Vizinho(IList<Video> lista, Video atual, int passo)
        {
            int i = lista.IndexOf(atual) + passo;
            return lista.Contains(atual) && i >= 0 && i < lista.Count ? lista[i] : null;
        }

        /// <summary>75,2 → "1:15".</summary>
        public static string Tempo(double segundos)
        {
            int s = (int)Math.Max(0, segundos);
            return s / 60 + ":" + (s % 60).ToString("00");
        }

        public static bool Matches(Video v, string q) => TextSearch.Matches(q, v.Nome, v.Frase, "vídeos");
    }
}

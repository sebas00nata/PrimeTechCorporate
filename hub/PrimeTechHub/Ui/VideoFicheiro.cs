using System.IO;

namespace PrimeTechHub.Ui
{
    /// <summary>
    /// Um vídeo de hub/videos/finais: o .mp4 e a imagem do último fotograma, com o mesmo nome.
    /// Qualquer um pode faltar (uma cópia antiga do projeto, por exemplo): o Hub vive bem sem eles.
    /// </summary>
    internal sealed class VideoFicheiro
    {
        /// <summary>Caminho do .mp4, ou null se não existir.</summary>
        public string Video { get; private set; }

        /// <summary>Caminho da imagem que fica parada, ou null se não existir.</summary>
        public string Imagem { get; private set; }

        /// <summary>O que se vê, para quem usa um leitor de ecrã.</summary>
        public string Descricao { get; private set; }

        /// <summary>Sem a imagem não há nada que mostrar quando o vídeo para ou falha.</summary>
        public bool Existe => Imagem != null;

        public static VideoFicheiro Procurar(string raiz, string nome, string descricao)
        {
            var pasta = Path.Combine(raiz, "hub", "videos", "finais");
            return new VideoFicheiro
            {
                Video = SeExiste(Path.Combine(pasta, nome + ".mp4")),
                Imagem = SeExiste(Path.Combine(pasta, nome + ".png")),
                Descricao = descricao,
            };
        }

        private static string SeExiste(string caminho) => File.Exists(caminho) ? caminho : null;
    }
}

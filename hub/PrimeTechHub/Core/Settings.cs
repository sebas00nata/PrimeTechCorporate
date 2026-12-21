using System;
using System.Globalization;
using System.IO;

namespace PrimeTechHub.Core
{
    /// <summary>Escolhas guardadas em cada PC (%LOCALAPPDATA%\PrimeTech Hub\definicoes.txt), no formato chave=valor.</summary>
    public class Settings
    {
        public const double ZoomMin = 0.6;
        public const double ZoomMax = 2.0;

        public static string DefaultPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrimeTech Hub", "definicoes.txt");

        private double _zoom = 1.0;

        /// <summary>Mostra os botões técnicos (código, pastas, ramo).</summary>
        public bool Programador { get; set; }

        /// <summary>Pasta deste PC com os documentos de negócio privados (nunca vão para o repositório). Null = por escolher.</summary>
        public string PastaPrivada { get; set; }

        /// <summary>Tamanho da letra no leitor de documentos.</summary>
        public double Zoom
        {
            get => _zoom;
            set => _zoom = Math.Max(ZoomMin, Math.Min(ZoomMax, value));
        }

        public static Settings Load(string path)
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(path)) return s;
                foreach (var line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    var val = line.Substring(eq + 1).Trim();
                    if (key == "programador") s.Programador = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase);
                    else if (key == "zoom" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var z)) s.Zoom = z;
                    else if (key == "pasta_privada" && val.Length > 0) s.PastaPrivada = val;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return s;
        }

        public void Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path,
                    "programador=" + (Programador ? "1" : "0") + Environment.NewLine +
                    "zoom=" + Zoom.ToString("0.##", CultureInfo.InvariantCulture) + Environment.NewLine +
                    (string.IsNullOrWhiteSpace(PastaPrivada) ? "" : "pasta_privada=" + PastaPrivada.Trim() + Environment.NewLine));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}

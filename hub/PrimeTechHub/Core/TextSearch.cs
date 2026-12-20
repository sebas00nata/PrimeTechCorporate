using System.Globalization;
using System.Linq;
using System.Text;

namespace PrimeTechHub.Core
{
    /// <summary>Procura sem ligar a acentos nem maiúsculas: "guiao" encontra "Guião".</summary>
    public static class TextSearch
    {
        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            bool space = false;
            foreach (var ch in s.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsWhiteSpace(ch))
                {
                    if (!space && sb.Length > 0) sb.Append(' ');
                    space = true;
                    continue;
                }
                sb.Append(char.ToLowerInvariant(ch));
                space = false;
            }
            return sb.ToString().TrimEnd();
        }

        /// <summary>Verdadeiro se todas as palavras da procura aparecerem em algum dos campos. Procura vazia encontra tudo.</summary>
        public static bool Matches(string query, params string[] campos)
        {
            var words = Normalize(query).Split(' ').Where(w => w.Length > 0).ToArray();
            if (words.Length == 0) return true;
            var hay = string.Join(" ", (campos ?? new string[0]).Where(c => !string.IsNullOrEmpty(c)).Select(Normalize));
            return hay.Length > 0 && words.All(w => hay.Contains(w));
        }
    }
}

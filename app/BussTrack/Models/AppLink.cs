using System.Text.RegularExpressions;

namespace BussTrack.Models;

/// <summary>
/// O link com que o site abre a app já com a sessão: busstrack://entrar?codigo=&lt;43 caracteres&gt;.
/// O código vale 60 s e só se usa uma vez (ver base-dados/funcoes/entrar-com-codigo).
/// </summary>
public static partial class AppLink
{
	/// <summary>O código de entrada do link, ou null se o link não for um link de entrada válido.</summary>
	public static string? TryGetLoginCode(Uri uri)
	{
		if (!uri.IsAbsoluteUri || uri.Scheme != "busstrack" || uri.Host != "entrar")
			return null;

		foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			var pair = part.Split('=', 2);
			if (pair.Length == 2 && pair[0] == "codigo")
			{
				var code = Uri.UnescapeDataString(pair[1]);
				return CodeFormat().IsMatch(code) ? code : null;
			}
		}
		return null;
	}

	/// <summary>32 bytes em base64url, sem "=".</summary>
	[GeneratedRegex("^[A-Za-z0-9_-]{43}$")]
	private static partial Regex CodeFormat();
}

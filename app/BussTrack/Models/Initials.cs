using System.Globalization;

namespace BussTrack.Models;

/// <summary>A letra do círculo da conta (Perfil).</summary>
public static class Initials
{
	static readonly CultureInfo Portuguese = new("pt-PT");

	/// <summary>A primeira letra (ou algarismo) do nome, em maiúscula. Null se o nome não tiver nenhuma.</summary>
	public static string? Of(string? name)
	{
		foreach (var character in name ?? "")
		{
			if (char.IsLetterOrDigit(character))
				return char.ToUpper(character, Portuguese).ToString();
		}
		return null;
	}
}

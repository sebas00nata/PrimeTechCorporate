namespace BussTrack.Services;

/// <summary>
/// Linhas favoritas (pelo número, ex.: "901"). Ficam guardadas no telemóvel (Preferences),
/// por isso continuam lá depois de fechar a app.
/// </summary>
public static class FavoriteLines
{
	const string Key = "linhasFavoritas";

	static HashSet<string>? _numbers;

	static HashSet<string> Numbers => _numbers ??=
		Preferences.Default.Get(Key, "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

	public static bool Contains(string lineNumber) => Numbers.Contains(lineNumber);

	/// <summary>Aumenta 1 em cada mudança: o Início compara-o para saber se tem de refazer as favoritas.</summary>
	public static int Version { get; private set; }

	/// <summary>Marca ou desmarca a linha. Devolve true se ficou favorita.</summary>
	public static bool Toggle(string lineNumber)
	{
		Version++;
		if (!Numbers.Remove(lineNumber))
			Numbers.Add(lineNumber);
		Preferences.Default.Set(Key, string.Join(',', Numbers));
		return Numbers.Contains(lineNumber);
	}
}

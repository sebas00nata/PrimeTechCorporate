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

	/// <summary>Todas as favoritas, por ordem (uma cópia).</summary>
	public static IReadOnlyList<string> All => Numbers.Order(StringComparer.Ordinal).ToList();

	/// <summary>Quando a pessoa marca ou desmarca uma linha (com sessão, vai para a conta: ver FavoritesSync).</summary>
	public static event Action? Changed;

	/// <summary>Quando a lista vem da conta (depois de entrar): o Perfil atualiza-se se estiver à vista.</summary>
	public static event Action? Replaced;

	/// <summary>Marca ou desmarca a linha. Devolve true se ficou favorita.</summary>
	public static bool Toggle(string lineNumber)
	{
		Version++;
		if (!Numbers.Remove(lineNumber))
			Numbers.Add(lineNumber);
		Save();
		Changed?.Invoke();
		return Numbers.Contains(lineNumber);
	}

	/// <summary>
	/// Passa a ter exatamente estas favoritas (as da conta, depois de juntar). Não dispara
	/// <see cref="Changed"/>: a lista já veio da conta, não há nada para lhe enviar.
	/// </summary>
	public static void ReplaceAll(IEnumerable<string> lineNumbers)
	{
		var next = lineNumbers.ToHashSet();
		if (next.SetEquals(Numbers))
			return;
		Version++;
		_numbers = next;
		Save();
		Replaced?.Invoke();
	}

	static void Save() => Preferences.Default.Set(Key, string.Join(',', Numbers));
}

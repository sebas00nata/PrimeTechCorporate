namespace BussTrack.Models;

/// <summary>Juntar as linhas favoritas do telemóvel às da conta.</summary>
public static class FavoritesMerge
{
	/// <summary>As duas listas juntas, sem repetidos e por ordem (ex.: ["901"] + ["903", "901"] → ["901", "903"]).</summary>
	public static IReadOnlyList<string> Union(IEnumerable<string> local, IEnumerable<string> account) =>
		local.Concat(account).Distinct().Order(StringComparer.Ordinal).ToList();
}

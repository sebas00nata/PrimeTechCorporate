namespace BussTrack.Models;

/// <summary>Os próximos autocarros para uma cidade: o primeiro e os seguintes.</summary>
public record DepartureGroup<T>(string Destination, T Next, IReadOnlyList<T> Later);

/// <summary>Agrupa os próximos autocarros do Início por cidade (destino final), sem repetir cidades.</summary>
public static class DepartureGroups
{
	/// <summary>
	/// Um grupo por cidade, pela ordem do primeiro autocarro de cada uma.
	/// <paramref name="ordered"/> tem de vir por ordem de hora.
	/// </summary>
	/// <param name="maxGroups">Quantas cidades, no máximo.</param>
	/// <param name="laterCount">Quantos autocarros seguintes se guardam por cidade.</param>
	public static List<DepartureGroup<T>> ByDestination<T>(IEnumerable<T> ordered, Func<T, string> destination, int maxGroups, int laterCount)
	{
		var groups = new List<(string Destination, T Next, List<T> Later)>();
		foreach (var item in ordered)
		{
			var to = destination(item);
			var index = groups.FindIndex(g => g.Destination == to);
			if (index >= 0)
			{
				if (groups[index].Later.Count < laterCount)
					groups[index].Later.Add(item);
			}
			else if (groups.Count < maxGroups)
			{
				groups.Add((to, item, []));
			}
		}
		return groups.Select(g => new DepartureGroup<T>(g.Destination, g.Next, g.Later)).ToList();
	}

	/// <summary>"Depois às 13:55 e 14:05", "Depois às 13:55", ou null sem seguintes.</summary>
	public static string? LaterText(IReadOnlyList<string> times) => times.Count switch
	{
		0 => null,
		1 => $"Depois às {times[0]}",
		_ => $"Depois às {string.Join(", ", times.Take(times.Count - 1))} e {times[^1]}",
	};
}

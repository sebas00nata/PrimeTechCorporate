namespace BussTrack.Models;

/// <summary>Uma paragem com a sua posição GPS, para desenhar no mapa.</summary>
public class MapStop
{
	/// <summary>Número da paragem no OpenStreetMap (serve para a identificar).</summary>
	public long OsmId { get; init; }
	public required string Name { get; init; }
	public string? Street { get; init; }
	public double Latitude { get; init; }
	public double Longitude { get; init; }
	public bool HasShelter { get; init; }
	public bool HasBench { get; init; }

	/// <summary>Texto curto com o que a paragem tem, ex.: "Abrigo · Banco".</summary>
	public string Amenities
	{
		get
		{
			var parts = new List<string>();
			if (HasShelter) parts.Add("Abrigo");
			if (HasBench) parts.Add("Banco");
			return parts.Count == 0 ? "Sem abrigo" : string.Join(" · ", parts);
		}
	}
}

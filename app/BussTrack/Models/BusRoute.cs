namespace BussTrack.Models;

/// <summary>O percurso de uma linha no mapa: a linha desenhada pelas estradas e as paragens por ordem.</summary>
public class BusRoute
{
	public required string Number { get; init; }
	public required string Name { get; init; }

	/// <summary>Cor da linha no mapa, ex.: "#38BDF8".</summary>
	public required string Color { get; init; }

	public required IReadOnlyList<RouteStop> Stops { get; init; }

	/// <summary>Pontos do percurso pelas estradas, do início ao fim.</summary>
	public required IReadOnlyList<GeoPoint> Path { get; init; }
}

/// <summary>Uma paragem do percurso. O nome é igual ao dos horários, para se encontrar as horas.</summary>
public class RouteStop
{
	public required string Name { get; init; }
	public double Latitude { get; init; }
	public double Longitude { get; init; }
}

public readonly record struct GeoPoint(double Latitude, double Longitude);

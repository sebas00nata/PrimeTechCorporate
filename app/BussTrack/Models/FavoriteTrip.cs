namespace BussTrack.Models;

/// <summary>Uma viagem que o passageiro guardou nos favoritos (ex.: Casa → Escola).</summary>
public class FavoriteTrip
{
	public required string LineNumber { get; init; }
	public required string Title { get; init; }
	public required string StopName { get; init; }
	public int MinutesUntilArrival { get; init; }
}

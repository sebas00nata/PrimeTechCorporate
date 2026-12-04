namespace BussTrack.Models;

/// <summary>Uma paragem perto do passageiro e quando chega o próximo autocarro.</summary>
public class NearbyStop
{
	public required string Name { get; init; }
	public int DistanceMeters { get; init; }
	public IReadOnlyList<string> Lines { get; init; } = [];
	public int MinutesUntilNextBus { get; init; }

	/// <summary>Texto da segunda linha do cartão, ex.: "150 m · 101 · 205".</summary>
	public string Details => string.Join(" · ", new[] { $"{DistanceMeters} m" }.Concat(Lines));
}

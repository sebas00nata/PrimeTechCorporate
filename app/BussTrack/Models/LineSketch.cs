namespace BussTrack.Models;

/// <summary>Uma paragem desenhada na linha do Início.</summary>
/// <param name="Town">A localidade, sem o pormenor entre parênteses.</param>
/// <param name="IsHome">É a paragem de casa (Samora Correia), desenhada em destaque.</param>
public record SketchStop(string Town, TimeSpan Time, bool IsHome);

/// <summary>
/// A linha desenhada do Início: um autocarro numa reta com, no máximo, 5 paragens
/// (origem, a anterior a casa, casa, a seguinte e o destino). Só lógica, sem MAUI:
/// o desenho está no <c>LineSketchView</c>.
/// </summary>
/// <remarks>
/// A posição vem do horário. Quando houver GPS do condutor, troca-se <see cref="BusPosition"/>
/// pela posição real sem mexer no desenho.
/// Nos métodos de texto, <c>now == null</c> quer dizer que o autocarro é de amanhã.
/// </remarks>
public sealed class LineSketch
{
	readonly int _homeTripIndex;

	LineSketch(BusTrip trip, IReadOnlyList<SketchStop> stops, IReadOnlyList<bool> gapAfter, int homeIndex, int homeTripIndex)
	{
		Trip = trip;
		Stops = stops;
		GapAfter = gapAfter;
		HomeIndex = homeIndex;
		_homeTripIndex = homeTripIndex;
	}

	public BusTrip Trip { get; }

	/// <summary>As paragens desenhadas (2 a 5), por ordem.</summary>
	public IReadOnlyList<SketchStop> Stops { get; }

	/// <summary>Tamanho <c>Stops.Count - 1</c>: true quando há paragens escondidas (o "…") a seguir à paragem i.</summary>
	public IReadOnlyList<bool> GapAfter { get; }

	public int HomeIndex { get; }

	SketchStop HomeStop => Stops[HomeIndex];
	TripStop Origin => Trip.First;

	public static LineSketch Build(BusTrip trip, string homeTown)
	{
		var stops = trip.Stops;
		var home = -1;
		for (var i = 0; i < stops.Count; i++)
		{
			if (stops[i].Town == homeTown)
			{
				home = i;
				break;
			}
		}
		if (home < 0)
			throw new ArgumentException($"A viagem {trip.LineNumber} não passa em {homeTown}.", nameof(trip));

		var indices = new SortedSet<int> { 0, home, stops.Count - 1 };
		for (var i = home - 1; i >= 0; i--)
		{
			if (stops[i].Town != homeTown)
			{
				indices.Add(i);
				break;
			}
		}
		for (var i = home + 1; i < stops.Count; i++)
		{
			if (stops[i].Town != homeTown)
			{
				indices.Add(i);
				break;
			}
		}

		var ordered = indices.ToList();
		var drawn = ordered.Select(i => new SketchStop(stops[i].Town, stops[i].Time, i == home)).ToList();
		var gaps = ordered.Zip(ordered.Skip(1), (a, b) => b - a > 1).ToList();
		return new LineSketch(trip, drawn, gaps, ordered.IndexOf(home), home);
	}

	/// <summary>Onde está o autocarro na reta: 0 na primeira paragem desenhada, 1 na última (igualmente espaçadas).</summary>
	public double BusPosition(TimeSpan now)
	{
		if (Stops.Count < 2)
			return 0;
		now = Trip.AlignNow(now);
		if (now <= Stops[0].Time)
			return 0;
		if (now >= Stops[^1].Time)
			return 1;

		for (var i = 0; i < Stops.Count - 1; i++)
		{
			var from = Stops[i].Time;
			var to = Stops[i + 1].Time;
			if (now < from || now >= to)
				continue;
			var length = (to - from).TotalSeconds;
			var fraction = length <= 0 ? 1 : (now - from).TotalSeconds / length;
			return (i + fraction) / (Stops.Count - 1);
		}
		return 1;
	}

	/// <summary>O texto por baixo de casa: "Samora Correia · 7 min", "… · agora", "… · 08:33" ou "amanhã às 07:18".</summary>
	public string HomeLabel(TimeSpan? now)
	{
		var homeTime = Trip.Stops[_homeTripIndex].TimeText;
		if (now is not { } t)
			return $"amanhã às {homeTime}";

		var minutes = MinutesToHome(t);
		var when = minutes <= 1 ? "agora" : minutes < 60 ? $"{minutes} min" : homeTime;
		return $"{HomeStop.Town} · {when}";
	}

	/// <summary>A frase por baixo da linha, só enquanto o autocarro ainda não partiu (ou é de amanhã).</summary>
	public string? Caption(TimeSpan? now)
	{
		if (now is not { } t)
			return $"Amanhã, parte de {Origin.Town} às {Origin.TimeText}";
		return Trip.AlignNow(t) < Origin.Time ? $"Parte de {Origin.Town} às {Origin.TimeText}" : null;
	}

	/// <summary>A descrição do desenho para o TalkBack.</summary>
	public string Describe(TimeSpan? now)
	{
		var start = $"Linha {Trip.LineNumber} para {Trip.Last.Town}. ";
		var home = HomeStop.Town;
		var homeTime = Trip.Stops[_homeTripIndex].TimeText;

		if (now is not { } t)
			return start + $"Amanhã parte de {Origin.Town} às {Origin.TimeText} e passa em {home} às {homeTime}.";

		var aligned = Trip.AlignNow(t);
		var minutes = MinutesToHome(t);
		var when = minutes == 1 ? "daqui a 1 minuto" : minutes < 60 ? $"daqui a {minutes} minutos" : $"às {homeTime}";

		if (aligned < Origin.Time)
			return start + $"Ainda não partiu: parte de {Origin.Town} às {Origin.TimeText} e chega a {home} {when}.";
		if (minutes <= 0)
			return start + $"O autocarro está a chegar a {home}.";

		var lastPassed = Trip.Stops.Count(s => s.Time <= aligned) - 1;
		var a = Trip.Stops[lastPassed].Town;
		var b = Trip.Stops[Math.Min(lastPassed + 1, Trip.Stops.Count - 1)].Town;
		return start + (a == b
			? $"O autocarro está em {a} e chega a {home} {when}."
			: $"O autocarro está entre {a} e {b} e chega a {home} {when}.");
	}

	int MinutesToHome(TimeSpan now) =>
		(int)Math.Ceiling((Trip.Stops[_homeTripIndex].Time - Trip.AlignNow(now)).TotalMinutes);
}

namespace BussTrack.Models;

/// <summary>Um autocarro a sair de uma localidade, com o destino final.</summary>
public record Departure(BusTrip Trip, TripStop Stop, string Destination)
{
	public TimeSpan Time => Stop.Time;
}

/// <summary>Os autocarros que saem de uma localidade num dia (Início e cartão de cima do Mapa).</summary>
public static class TownDepartures
{
	/// <summary>Todos os que passam em <paramref name="town"/> nesse dia, também os que acabam lá.</summary>
	public static List<Departure> PassingBy(IEnumerable<BusTrip> trips, DateTime date, string town) =>
		Find(trips, date, town, withArrivals: true);

	/// <summary>
	/// Os que saem de <paramref name="town"/> para outra localidade nesse dia, por ordem de hora. Conta com
	/// os feriados (horário de fim de semana) e com as férias (sem os autocarros do período escolar).
	/// </summary>
	public static List<Departure> On(IEnumerable<BusTrip> trips, DateTime date, string town) =>
		Find(trips, date, town, withArrivals: false);

	static List<Departure> Find(IEnumerable<BusTrip> trips, DateTime date, string town, bool withArrivals)
	{
		var days = SchoolCalendar.ServiceDaysFor(date);
		var period = SchoolCalendar.For(date);
		var list = new List<Departure>();
		foreach (var trip in trips)
		{
			if (trip.Days != days || !trip.RunsOn(date, period))
				continue;
			var stop = trip.Stops.FirstOrDefault(s => s.Town == town);
			if (stop is null || (!withArrivals && trip.Last.Town == town))
				continue; // não passa cá, ou acaba cá (não é uma "saída")
			list.Add(new Departure(trip, stop, trip.Last.Town));
		}
		return list.OrderBy(d => d.Time).ToList();
	}

	/// <summary>
	/// A localidade onde se vê a próxima passagem de uma linha: <paramref name="preferred"/> se lá passar,
	/// senão a da zona por onde ela passa (a 942 não vem a Samora Correia, só a Porto Alto e Arados).
	/// </summary>
	public static string TownOf(IEnumerable<BusTrip> trips, string preferred)
	{
		string? other = null;
		foreach (var trip in trips)
		{
			if (trip.Stops.Any(s => s.Town == preferred))
				return preferred;
			other ??= trip.LocalStop.Town;
		}
		return other ?? preferred;
	}

	/// <summary>"agora", "em 12 min" ou "em 1 h 05". Arredonda para cima, como o Início.</summary>
	public static string WaitText(TimeSpan wait)
	{
		if (wait.TotalMinutes < 1)
			return "agora";
		var minutes = (int)Math.Ceiling(wait.TotalMinutes);
		return minutes < 60 ? $"em {minutes} min" : $"em {minutes / 60} h {minutes % 60:00}";
	}
}

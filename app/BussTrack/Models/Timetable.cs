namespace BussTrack.Models;

/// <summary>Em que dias circula um autocarro.</summary>
public enum ServiceDays
{
	/// <summary>Segunda a sexta-feira.</summary>
	Weekdays,

	/// <summary>Sábados, domingos e feriados.</summary>
	Weekends,
}

/// <summary>Período escolar ou férias: alguns autocarros só circulam num deles.</summary>
public enum SchoolPeriod
{
	/// <summary>Período escolar (aulas).</summary>
	School,

	/// <summary>Fora do período escolar (férias).</summary>
	Holidays,
}

public static class SchoolCalendar
{
	/// <summary>
	/// Palpite para o período de hoje, a partir das férias que se repetem todos os anos
	/// (verão e Natal). A Páscoa e outras pausas mudam de ano para ano: aí escolhe-se à mão.
	/// </summary>
	public static SchoolPeriod Today()
	{
		var today = DateTime.Today;
		var holidays = today.Month is 7 or 8
			|| (today.Month == 9 && today.Day < 14)
			|| (today.Month == 12 && today.Day >= 20)
			|| (today.Month == 1 && today.Day <= 3);
		return holidays ? SchoolPeriod.Holidays : SchoolPeriod.School;
	}
}

/// <summary>Uma linha da Ribatejana (ex.: 901 Coruche ⇄ Lisboa) com todos os seus autocarros.</summary>
public class BusLine
{
	public required string Number { get; init; }
	public required string Name { get; init; }
	public required IReadOnlyList<BusTrip> Trips { get; init; }
}

/// <summary>Uma paragem de um autocarro, com a hora a que lá passa.</summary>
public class TripStop
{
	public required string Name { get; init; }

	/// <summary>Hora desde a meia-noite. Passa das 24h quando a viagem atravessa a meia-noite.</summary>
	public TimeSpan Time { get; init; }

	/// <summary>A localidade, sem o pormenor entre parênteses: "Porto Alto (Lidl)" → "Porto Alto".</summary>
	public string Town => Name.Split(" (")[0];

	public string TimeText => $"{(int)Time.TotalHours % 24:00}:{Time.Minutes:00}";
}

/// <summary>Um autocarro (uma viagem) de uma linha, do início ao fim do percurso.</summary>
public class BusTrip
{
	/// <summary>As localidades da zona da app, por ordem de preferência para mostrar no cartão.</summary>
	static readonly string[] HomeTowns = ["Samora Correia", "Porto Alto", "Arados"];

	public required string LineNumber { get; init; }
	public ServiceDays Days { get; init; }

	/// <summary>Restrição do horário, ex.: "Só em período escolar". Vazio quando circula sempre.</summary>
	public string? Note { get; init; }

	/// <summary>O único período em que circula (nota A ou D do PDF), ou null quando circula nos dois.</summary>
	public SchoolPeriod? OnlyIn { get; init; }

	/// <summary>Se este autocarro circula no período <paramref name="period"/>.</summary>
	public bool RunsIn(SchoolPeriod period) => OnlyIn is null || OnlyIn == period;

	public required IReadOnlyList<TripStop> Stops { get; init; }

	public TripStop First => Stops[0];
	public TripStop Last => Stops[^1];
	/// <summary>
	/// "Coruche → Lisboa". Quando começa e acaba na mesma localidade usa o nome completo
	/// da paragem, ex.: "Samora Correia (Urb. Brejo) → Samora Correia".
	/// </summary>
	public string Route => First.Town != Last.Town
		? $"{First.Town} → {Last.Town}"
		: $"{First.Name} → {Last.Name}";

	/// <summary>A paragem de Samora Correia (ou Porto Alto / Arados) por onde este autocarro passa.</summary>
	public TripStop LocalStop =>
		HomeTowns.Select(town => Stops.FirstOrDefault(s => s.Town == town)).FirstOrDefault(s => s is not null)
		?? First;

	/// <summary>
	/// O pedaço desta viagem que leva de <paramref name="fromTown"/> a <paramref name="toTown"/>,
	/// ou null quando o autocarro não passa nas duas por essa ordem.
	/// Apanha-se na primeira paragem da localidade de partida e sai-se na primeira da de chegada.
	/// </summary>
	public Journey? FindJourney(string fromTown, string toTown)
	{
		if (fromTown == toTown)
			return null;

		for (var from = 0; from < Stops.Count; from++)
		{
			if (Stops[from].Town != fromTown)
				continue;

			for (var to = from + 1; to < Stops.Count; to++)
			{
				if (Stops[to].Town == toTown)
					return new Journey(this, Stops.Skip(from).Take(to - from + 1).ToList());
			}
			return null; // passa na partida mas já não passa no destino depois dela
		}
		return null;
	}

	/// <summary>
	/// Onde vai o autocarro à hora <paramref name="now"/> e quanto falta para chegar à próxima localidade.
	/// </summary>
	public TripProgress GetProgress(TimeSpan now)
	{
		// Viagens depois da meia-noite: às 00:10 ainda estamos "nas 24:10" do dia anterior.
		if (Last.Time.TotalHours >= 24 && now < Last.Time - TimeSpan.FromDays(1))
			now += TimeSpan.FromDays(1);

		if (now < First.Time)
		{
			var nextTown = Stops.Skip(1).FirstOrDefault(s => s.Town != First.Town) ?? Last;
			return new TripProgress(
				State: TripState.NotStarted,
				NextStopIndex: 0,
				Headline: $"Parte de {First.Name} daqui a {FormatWait(First.Time - now)}",
				Detail: $"Chega a {nextTown.Town} às {nextTown.TimeText}");
		}

		if (now >= Last.Time)
		{
			return new TripProgress(
				State: TripState.Finished,
				NextStopIndex: Stops.Count,
				Headline: "Este autocarro já terminou a viagem",
				Detail: $"Chegou a {Last.Name} às {Last.TimeText}");
		}

		// Está a meio do caminho: a última paragem por onde já passou e a próxima localidade.
		var lastPassed = Stops.Count(s => s.Time <= now) - 1;
		var currentTown = Stops[lastPassed].Town;
		var nextIndex = lastPassed + 1;
		var townIndex = nextIndex;
		while (townIndex < Stops.Count - 1 && Stops[townIndex].Town == currentTown)
			townIndex++;

		var target = Stops[townIndex];
		return new TripProgress(
			State: TripState.OnTheWay,
			NextStopIndex: nextIndex,
			Headline: $"Chega a {target.Town} daqui a {FormatWait(target.Time - now)}",
			Detail: $"A caminho de {target.Name} · previsto às {target.TimeText}");
	}

	static string FormatWait(TimeSpan wait)
	{
		var minutes = (int)Math.Ceiling(wait.TotalMinutes);
		if (minutes < 1)
			return "menos de 1 min";
		if (minutes < 60)
			return $"{minutes} min";
		return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60:00} min";
	}
}

public enum TripState { NotStarted, OnTheWay, Finished }

/// <summary>
/// Uma viagem de uma localidade para outra num autocarro (o que aparece na pesquisa "de onde → para onde").
/// </summary>
/// <param name="Stops">As paragens entre a partida e a chegada, as duas incluídas.</param>
public record Journey(BusTrip Trip, IReadOnlyList<TripStop> Stops)
{
	public TripStop From => Stops[0];
	public TripStop To => Stops[^1];
	public TimeSpan Duration => To.Time - From.Time;

	public string DurationText => Duration.TotalMinutes < 60
		? $"{(int)Duration.TotalMinutes} min"
		: $"{(int)Duration.TotalHours} h {Duration.Minutes:00}";
}

/// <summary>Estado de um autocarro num dado momento (para o cartão aberto).</summary>
/// <param name="NextStopIndex">Primeira paragem onde ainda não passou (= número de paragens quando já acabou).</param>
public record TripProgress(TripState State, int NextStopIndex, string Headline, string Detail);

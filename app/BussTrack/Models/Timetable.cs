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

/// <summary>
/// O calendário que decide que horário vale num dia: feriados nacionais (que usam o horário de
/// fim de semana) e um palpite para o período escolar. O palpite pode falhar uns dias (cada
/// agrupamento de escolas tem o seu calendário): por isso o período também se escolhe à mão.
/// </summary>
public static class SchoolCalendar
{
	/// <summary>Palpite para o período escolar de hoje.</summary>
	public static SchoolPeriod Today() => For(DateTime.Today);

	/// <summary>
	/// Palpite para o período escolar de <paramref name="date"/>: férias de verão (julho a meados de
	/// setembro), Natal (20 dez – 3 jan), Carnaval (seg–qua) e Páscoa (da segunda antes à sexta depois).
	/// </summary>
	public static SchoolPeriod For(DateTime date)
	{
		date = date.Date;
		var easter = EasterSunday(date.Year);
		var holidays = date.Month is 7 or 8
			|| (date.Month == 9 && date.Day < 14)
			|| (date.Month == 12 && date.Day >= 20)
			|| (date.Month == 1 && date.Day <= 3)
			|| (date >= easter.AddDays(-48) && date <= easter.AddDays(-46)) // Carnaval
			|| (date >= easter.AddDays(-6) && date <= easter.AddDays(5));   // Páscoa
		return holidays ? SchoolPeriod.Holidays : SchoolPeriod.School;
	}

	/// <summary>Que horário vale em <paramref name="date"/>: ao sábado, domingo e feriados é o de fim de semana.</summary>
	public static ServiceDays ServiceDaysFor(DateTime date) =>
		date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || IsHoliday(date)
			? ServiceDays.Weekends
			: ServiceDays.Weekdays;

	/// <summary>Feriados nacionais de Portugal (os fixos e os que dependem da Páscoa).</summary>
	public static bool IsHoliday(DateTime date)
	{
		date = date.Date;
		if (FixedHolidays.Contains((date.Month, date.Day)))
			return true;

		var easter = EasterSunday(date.Year);
		return date == easter.AddDays(-2)  // Sexta-feira Santa
			|| date == easter               // Páscoa
			|| date == easter.AddDays(60);  // Corpo de Deus
	}

	/// <summary>Nos dias úteis de agosto, fora do período escolar, a Ribatejana tem um horário próprio (com menos autocarros).</summary>
	public static bool IsAugustTimetable(DateTime date, SchoolPeriod period) =>
		date.Month == 8 && period == SchoolPeriod.Holidays;

	/// <summary>
	/// Frase curta a mostrar por baixo da escolha do período, ou null quando não há nada a explicar.
	/// Ao fim de semana não se escolhe período: a Ribatejana tem um só horário, sem notas de período.
	/// </summary>
	public static string? TimetableHint(ServiceDays days, DateTime date, SchoolPeriod period) =>
		days == ServiceDays.Weekends
			? "Ao fim de semana e nos feriados há um só horário, igual no período escolar e no não escolar."
			: IsAugustTimetable(date, period)
				? "Em agosto vale o horário de verão da Ribatejana, com menos autocarros."
				: null;

	/// <summary>Quinta-feira da Ascensão (39 dias depois da Páscoa): alguns autocarros não se fazem.</summary>
	public static DateTime AscensionThursday(int year) => EasterSunday(year).AddDays(39);

	static readonly HashSet<(int Month, int Day)> FixedHolidays =
	[
		(1, 1), (4, 25), (5, 1), (6, 10), (8, 15), (10, 5), (11, 1), (12, 1), (12, 8), (12, 25),
	];

	/// <summary>Domingo de Páscoa (calendário gregoriano, algoritmo de Meeus/Jones/Butcher).</summary>
	static DateTime EasterSunday(int year)
	{
		var a = year % 19;
		var b = year / 100;
		var c = year % 100;
		var d = b / 4;
		var e = b % 4;
		var f = (b + 8) / 25;
		var g = (b - f + 1) / 3;
		var h = (19 * a + b - d - g + 15) % 30;
		var i = c / 4;
		var k = c % 4;
		var l = (32 + 2 * e + 2 * i - h - k) % 7;
		var m = (a + 11 * h + 22 * l) / 451;
		var month = (h + l - 7 * m + 114) / 31;
		var day = (h + l - 7 * m + 114) % 31 + 1;
		return new DateTime(year, month, day);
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

	/// <summary>Não circula nos dias úteis de agosto, que têm horário próprio (nota N).</summary>
	public bool SkipsAugust { get; init; }

	/// <summary>Só circula nos dias úteis de agosto (nota G).</summary>
	public bool OnlyInAugust { get; init; }

	/// <summary>Não circula na quinta-feira da Ascensão (nota L do PDF).</summary>
	public bool SkipsAscension { get; init; }

	/// <summary>Não circula a 13 de junho, feriado em Lisboa (nota K do PDF).</summary>
	public bool SkipsJune13 { get; init; }

	/// <summary>
	/// Se este autocarro circula no dia <paramref name="date"/>, no período <paramref name="period"/>.
	/// Agosto só conta fora do período escolar (o horário de agosto da Ribatejana é de férias).
	/// </summary>
	public bool RunsOn(DateTime date, SchoolPeriod period)
	{
		if (OnlyIn is not null && OnlyIn != period)
			return false;

		var august = SchoolCalendar.IsAugustTimetable(date, period);
		if ((SkipsAugust && august) || (OnlyInAugust && !august))
			return false;

		if (SkipsAscension && date.Date == SchoolCalendar.AscensionThursday(date.Year))
			return false;
		return !(SkipsJune13 && date.Month == 6 && date.Day == 13);
	}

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
		now = AlignNow(now);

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

	/// <summary>
	/// A hora <paramref name="now"/> na escala desta viagem. Nas viagens que passam da meia-noite,
	/// às 00:10 ainda estamos "nas 24:10" do dia em que o autocarro partiu.
	/// </summary>
	public TimeSpan AlignNow(TimeSpan now) =>
		Last.Time.TotalHours >= 24 && now < Last.Time - TimeSpan.FromDays(1)
			? now + TimeSpan.FromDays(1)
			: now;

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

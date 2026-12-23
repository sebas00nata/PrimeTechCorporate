using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>Os autocarros que saem de uma localidade num dia (Início e cartão de cima do Mapa).</summary>
public class TownDeparturesTests
{
	static readonly DateTime Wednesday = new(2026, 10, 14);  // dia útil, com aulas
	static readonly DateTime Saturday = new(2026, 10, 17);
	static readonly DateTime Holiday = new(2026, 12, 8);     // feriado a uma terça-feira
	static readonly DateTime ChristmasBreak = new(2026, 12, 23); // dia útil, sem aulas

	static BusTrip Trip(string line, ServiceDays days, SchoolPeriod? onlyIn, params (string Name, string At)[] stops) => new()
	{
		LineNumber = line,
		Days = days,
		OnlyIn = onlyIn,
		Stops = stops.Select(s => new TripStop { Name = s.Name, Time = TimeSpan.Parse(s.At) }).ToList(),
	};

	static readonly BusTrip[] Trips =
	[
		Trip("902", ServiceDays.Weekdays, null, ("Santarém", "13:00"), ("Samora Correia (Estação)", "14:05"), ("Vila Franca de Xira", "14:30")),
		Trip("901", ServiceDays.Weekdays, null, ("Coruche", "08:00"), ("Samora Correia (Estação)", "09:10"), ("Lisboa", "10:00")),
		Trip("903", ServiceDays.Weekdays, SchoolPeriod.School, ("Samora Correia (EB 2.3)", "12:00"), ("Granho", "13:00")),
		Trip("901", ServiceDays.Weekends, null, ("Coruche", "10:00"), ("Samora Correia (Estação)", "11:10"), ("Lisboa", "12:00")),
		Trip("919", ServiceDays.Weekdays, null, ("Vila Franca de Xira", "17:00"), ("Samora Correia (Estação)", "17:30")),
		Trip("942", ServiceDays.Weekdays, SchoolPeriod.School, ("Arados", "07:45"), ("Porto Alto (Lidl)", "07:57")),
	];

	static IEnumerable<string> Times(DateTime date, string town = "Samora Correia") =>
		TownDepartures.On(Trips, date, town).Select(d => d.Stop.TimeText);

	[Fact]
	public void VemPorOrdemDeHoraESemOsQueAcabamCa() =>
		Assert.Equal(["09:10", "12:00", "14:05"], Times(Wednesday));

	[Fact]
	public void AoFimDeSemanaENosFeriadosValeOHorarioDeFimDeSemana()
	{
		Assert.Equal(["11:10"], Times(Saturday));
		Assert.Equal(["11:10"], Times(Holiday));
	}

	[Fact]
	public void NasFeriasNaoAparecemOsDoPeriodoEscolar() =>
		Assert.Equal(["09:10", "14:05"], Times(ChristmasBreak));

	[Fact]
	public void DizParaOndeVaiCadaAutocarro() =>
		Assert.Equal(["Lisboa", "Granho", "Vila Franca de Xira"],
			TownDepartures.On(Trips, Wednesday, "Samora Correia").Select(d => d.Destination));

	/// <summary>Quem vê uma só linha quer saber todas as passagens, também as que acabam cá.</summary>
	[Fact]
	public void AsPassagensDeUmaLinhaContamComAsQueAcabamCa()
	{
		var line919 = Trips.Where(t => t.LineNumber == "919");
		Assert.Equal(["17:30"], TownDepartures.PassingBy(line919, Wednesday, "Samora Correia").Select(d => d.Stop.TimeText));
		var line942 = Trips.Where(t => t.LineNumber == "942");
		Assert.Equal(["07:57"], TownDepartures.PassingBy(line942, Wednesday, "Porto Alto").Select(d => d.Stop.TimeText));
		Assert.Empty(TownDepartures.PassingBy(line942, ChristmasBreak, "Porto Alto"));
	}

	[Fact]
	public void UmaLinhaQueNaoPassaNaVilaUsaALocalidadeDaZonaMaisPerto()
	{
		Assert.Equal("Samora Correia", TownDepartures.TownOf(Trips.Where(t => t.LineNumber == "902"), "Samora Correia"));
		Assert.Equal("Porto Alto", TownDepartures.TownOf(Trips.Where(t => t.LineNumber == "942"), "Samora Correia"));
		Assert.Equal("Samora Correia", TownDepartures.TownOf([], "Samora Correia"));
	}

	[Theory]
	[InlineData(0.5, "agora")]
	[InlineData(1, "em 1 min")]
	[InlineData(12.1, "em 13 min")] // como no Início: arredonda para cima
	[InlineData(59.5, "em 1 h 00")]
	[InlineData(65, "em 1 h 05")]
	public void QuantoFalta(double minutes, string expected) =>
		Assert.Equal(expected, TownDepartures.WaitText(TimeSpan.FromMinutes(minutes)));
}

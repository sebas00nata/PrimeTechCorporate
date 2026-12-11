using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>A linha desenhada do Início: que paragens se desenham, onde está o autocarro e os textos.</summary>
public class LineSketchTests
{
	const string Home = "Samora Correia";

	static BusTrip Trip(string line, params (string Name, string Time)[] stops) => new()
	{
		LineNumber = line,
		Stops = stops.Select(s => new TripStop { Name = s.Name, Time = ParseTime(s.Time) }).ToList(),
	};

	/// <summary>"07:18", "24:05" (depois da meia-noite) ou "06:59:59.9".</summary>
	static TimeSpan ParseTime(string text)
	{
		var parts = text.Split(':');
		return TimeSpan.FromHours(int.Parse(parts[0]))
			+ TimeSpan.FromMinutes(int.Parse(parts[1]))
			+ (parts.Length > 2 ? TimeSpan.FromSeconds(double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture)) : TimeSpan.Zero);
	}

	static TimeSpan At(string time) => ParseTime(time);

	static readonly BusTrip T901 = Trip("901",
		("Salvaterra de Magos", "06:40"),
		("Foros", "06:48"),
		("Benavente", "07:00"),
		("Samora Correia (Estação)", "07:18"),
		("Porto Alto", "07:25"),
		("Alcochete", "07:40"),
		("Lisboa", "08:20"));

	// ===== Que paragens se desenham =====

	[Fact]
	public void Build_OrigemAntesCasaDepoisDestino()
	{
		var sketch = LineSketch.Build(T901, Home);

		Assert.Equal(["Salvaterra de Magos", "Benavente", "Samora Correia", "Porto Alto", "Lisboa"], sketch.Stops.Select(s => s.Town));
		Assert.Equal([true, false, false, true], sketch.GapAfter);
		Assert.Equal(2, sketch.HomeIndex);
		Assert.True(sketch.Stops[2].IsHome);
	}

	[Fact]
	public void Build_VizinhosSaoDeOutraLocalidade()
	{
		var trip = Trip("902",
			("Benavente", "07:00"),
			("Samora Correia (Urb. Brejo)", "07:10"),
			("Samora Correia", "07:13"),
			("Porto Alto", "07:20"),
			("Vila Franca de Xira", "07:45"));

		var sketch = LineSketch.Build(trip, Home);

		Assert.Equal(["Benavente", "Samora Correia", "Porto Alto", "Vila Franca de Xira"], sketch.Stops.Select(s => s.Town));
		Assert.Equal(At("07:10"), sketch.Stops[1].Time);
		Assert.Equal([false, true, false], sketch.GapAfter);
		Assert.Equal(1, sketch.HomeIndex);
	}

	[Fact]
	public void Build_CasaEOrigem()
	{
		var trip = Trip("902",
			("Samora Correia (Urb. Brejo)", "07:00"),
			("Samora Correia", "07:03"),
			("Murteira", "07:08"),
			("Arados", "07:12"),
			("Porto Alto", "07:15"),
			("Vila Franca de Xira", "07:40"));

		var sketch = LineSketch.Build(trip, Home);

		Assert.Equal(["Samora Correia", "Murteira", "Vila Franca de Xira"], sketch.Stops.Select(s => s.Town));
		Assert.Equal(0, sketch.HomeIndex);
		Assert.Equal([true, true], sketch.GapAfter);
	}

	[Fact]
	public void Build_SemCasa_Lanca()
	{
		var trip = Trip("942", ("Coruche", "07:00"), ("Benavente", "07:30"));

		Assert.Throws<ArgumentException>(() => LineSketch.Build(trip, Home));
	}

	// ===== Onde está o autocarro =====

	[Fact]
	public void BusPosition_AntesDePartir_EZero() =>
		Assert.Equal(0, LineSketch.Build(T901, Home).BusPosition(At("06:30")));

	[Fact]
	public void BusPosition_EmCasa_EMeio() =>
		Assert.Equal(0.5, LineSketch.Build(T901, Home).BusPosition(At("07:18")));

	[Fact]
	public void BusPosition_MeioDoTroco() =>
		Assert.Equal(0.125, LineSketch.Build(T901, Home).BusPosition(At("06:50")), 1e-9);

	[Fact]
	public void BusPosition_TrocoSemDuracao_NaoDaNaN()
	{
		var trip = Trip("903", ("Benavente", "07:00"), ("Samora Correia", "07:00"), ("Lisboa", "07:30"));
		var sketch = LineSketch.Build(trip, Home);

		foreach (var now in new[] { At("07:00"), At("06:59:59.9") })
		{
			var position = sketch.BusPosition(now);
			Assert.True(double.IsFinite(position));
			Assert.InRange(position, 0, 1);
		}
	}

	[Fact]
	public void BusPosition_DepoisDaMeiaNoite()
	{
		var trip = Trip("901", ("Benavente", "23:50"), ("Samora Correia", "24:05"), ("Lisboa", "24:40"));

		var position = LineSketch.Build(trip, Home).BusPosition(At("00:10"));

		Assert.True(position > 0.5 && position < 1, $"posição {position}");
	}

	// ===== Textos =====

	[Fact]
	public void HomeLabel_Textos()
	{
		var sketch = LineSketch.Build(T901, Home);

		Assert.Equal("Samora Correia · 7 min", sketch.HomeLabel(At("07:11")));
		Assert.Equal("Samora Correia · agora", sketch.HomeLabel(At("07:17:30")));
		Assert.Equal("Samora Correia · 07:18", sketch.HomeLabel(At("06:03")));
		Assert.Equal("amanhã às 07:18", sketch.HomeLabel(null));
	}

	[Fact]
	public void Caption_Textos()
	{
		var sketch = LineSketch.Build(T901, Home);

		Assert.Equal("Parte de Salvaterra de Magos às 06:40", sketch.Caption(At("06:30")));
		Assert.Null(sketch.Caption(At("07:11")));
		Assert.Equal("Amanhã, parte de Salvaterra de Magos às 06:40", sketch.Caption(null));
	}

	[Fact]
	public void Describe_ACaminho() =>
		Assert.Equal(
			"Linha 901 para Lisboa. O autocarro está entre Benavente e Samora Correia e chega a Samora Correia daqui a 7 minutos.",
			LineSketch.Build(T901, Home).Describe(At("07:11")));

	[Fact]
	public void Describe_AindaNaoPartiu() =>
		Assert.Equal(
			"Linha 901 para Lisboa. Ainda não partiu: parte de Salvaterra de Magos às 06:40 e chega a Samora Correia daqui a 48 minutos.",
			LineSketch.Build(T901, Home).Describe(At("06:30")));

	[Fact]
	public void Describe_Amanha() =>
		Assert.Equal(
			"Linha 901 para Lisboa. Amanhã parte de Salvaterra de Magos às 06:40 e passa em Samora Correia às 07:18.",
			LineSketch.Build(T901, Home).Describe(null));

	// ===== Calendário (o Início usa-o para escolher o horário do dia) =====

	[Fact]
	public void ServiceDaysFor_Feriado8Dezembro() =>
		Assert.Equal(ServiceDays.Weekends, SchoolCalendar.ServiceDaysFor(new DateTime(2026, 12, 8)));

	[Fact]
	public void Describe_UmMinuto() =>
		Assert.EndsWith("daqui a 1 minuto.", LineSketch.Build(T901, Home).Describe(At("07:17")));
}

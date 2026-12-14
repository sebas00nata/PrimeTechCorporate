using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>As letras das notas dos PDFs (A, D, G, K, L, N, X) viram regras de cada autocarro.</summary>
public class TripNotesTests
{
	static readonly IReadOnlyList<TripStop> Stops =
	[
		new TripStop { Name = "Samora Correia (Estação)", Time = TimeSpan.FromMinutes(400) },
		new TripStop { Name = "Lisboa (Campo Grande)", Time = TimeSpan.FromMinutes(450) },
	];

	static readonly Dictionary<string, string> Visible = new()
	{
		["A"] = "Só em período escolar",
		["L"] = "Não se faz na quinta-feira da Ascensão",
	};

	static BusTrip Create(string codes, ServiceDays days = ServiceDays.Weekdays) =>
		TripNotes.CreateTrip("901", days, codes, Stops, Visible);

	[Fact]
	public void SemNotas_CirculaSempre()
	{
		var trip = Create("");
		Assert.Null(trip.OnlyIn);
		Assert.False(trip.SkipsAugust || trip.OnlyInAugust || trip.SkipsAscension || trip.SkipsJune13);
		Assert.Null(trip.Note);
	}

	[Fact]
	public void A_SoEmPeriodoEscolar() => Assert.Equal(SchoolPeriod.School, Create("A").OnlyIn);

	[Fact]
	public void D_SoForaDoPeriodoEscolar() => Assert.Equal(SchoolPeriod.Holidays, Create("D").OnlyIn);

	[Fact]
	public void K_N_G_L_ViramRegras()
	{
		Assert.True(Create("K").SkipsJune13);
		Assert.True(Create("N").SkipsAugust);
		Assert.True(Create("G").OnlyInAugust);
		Assert.True(Create("L").SkipsAscension);
	}

	[Fact]
	public void ONotaJuntaSoAsVisiveis() =>
		Assert.Equal("Só em período escolar · Não se faz na quinta-feira da Ascensão", Create("AKLN").Note);

	[Fact]
	public void GuardaALinhaOsDiasEAsParagens()
	{
		var trip = Create("", ServiceDays.Weekends);
		Assert.Equal("901", trip.LineNumber);
		Assert.Equal(ServiceDays.Weekends, trip.Days);
		Assert.Same(Stops, trip.Stops);
	}
}

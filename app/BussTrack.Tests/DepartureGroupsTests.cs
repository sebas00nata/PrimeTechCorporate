using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>Os próximos autocarros do Início agrupados por cidade (destino final).</summary>
public class DepartureGroupsTests
{
	// (destino, hora), já por ordem de hora, como vêm do Início.
	static readonly (string To, string At)[] Upcoming =
	[
		("Salvaterra de Magos", "13:45"),
		("Vila Franca de Xira", "13:55"),
		("Vila Franca de Xira", "14:05"),
		("Coruche", "14:20"),
		("Salvaterra de Magos", "14:45"),
		("Vila Franca de Xira", "15:05"),
		("Vila Franca de Xira", "16:05"),
		("Lisboa", "16:30"),
	];

	static List<DepartureGroup<(string To, string At)>> Group(int maxGroups = 5, int laterCount = 2) =>
		DepartureGroups.ByDestination(Upcoming, d => d.To, maxGroups, laterCount);

	[Fact]
	public void UmGrupoPorCidade_PelaOrdemDoPrimeiroAutocarro() =>
		Assert.Equal(["Salvaterra de Magos", "Vila Franca de Xira", "Coruche", "Lisboa"], Group().Select(g => g.Destination));

	[Fact]
	public void OProximoEOPrimeiroDaCidade() =>
		Assert.Equal("13:55", Group()[1].Next.At);

	[Fact]
	public void OsSeguintesSaoNoMaximoDois() =>
		Assert.Equal(["14:05", "15:05"], Group()[1].Later.Select(d => d.At));

	[Fact]
	public void CidadeComUmSoAutocarro_NaoTemSeguintes() =>
		Assert.Empty(Group()[2].Later);

	[Fact]
	public void LimitaONumeroDeCidades() =>
		Assert.Equal(["Salvaterra de Magos", "Vila Franca de Xira", "Coruche"], Group(maxGroups: 3).Select(g => g.Destination));

	[Fact]
	public void SemSeguintesPedidos_NaoGuardaNenhum() =>
		Assert.All(Group(laterCount: 0), g => Assert.Empty(g.Later));

	[Fact]
	public void ListaVazia_DaVazio() =>
		Assert.Empty(DepartureGroups.ByDestination(Array.Empty<string>(), s => s, 5, 2));

	[Fact]
	public void TextoDosSeguintes()
	{
		Assert.Equal("Depois às 13:55 e 14:05", DepartureGroups.LaterText(["13:55", "14:05"]));
		Assert.Equal("Depois às 13:55", DepartureGroups.LaterText(["13:55"]));
		Assert.Null(DepartureGroups.LaterText([]));
	}
}

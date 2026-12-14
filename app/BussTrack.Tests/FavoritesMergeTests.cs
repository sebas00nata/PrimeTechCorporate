using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>No login juntam-se as favoritas do telemóvel às da conta (ninguém perde as que tinha).</summary>
public class FavoritesMergeTests
{
	[Fact]
	public void JuntaSemRepetirEOrdena() =>
		Assert.Equal(["901", "903"], FavoritesMerge.Union(["901"], ["903", "901"]));

	[Fact]
	public void DuasListasVazias_DaVazia() =>
		Assert.Empty(FavoritesMerge.Union([], []));

	[Fact]
	public void ContaVazia_FicaComAsDoTelemovel() =>
		Assert.Equal(["942"], FavoritesMerge.Union(["942"], []));

	[Fact]
	public void TelemovelVazio_FicaComAsDaConta() =>
		Assert.Equal(["901", "919"], FavoritesMerge.Union([], ["919", "901"]));
}

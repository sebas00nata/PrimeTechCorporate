using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>O link do site que abre a app com a sessão: busstrack://entrar?codigo=…</summary>
public class AppLinkTests
{
	const string Valid = "Ab3_-Ab3_-Ab3_-Ab3_-Ab3_-Ab3_-Ab3_-Ab3_-Ab3";   // 43 caracteres de base64url

	[Fact]
	public void LinkCerto_DevolveOCodigo() =>
		Assert.Equal(Valid, AppLink.TryGetLoginCode(new Uri($"busstrack://entrar?codigo={Valid}")));

	[Fact]
	public void OutroCaminho_DevolveNull() =>
		Assert.Null(AppLink.TryGetLoginCode(new Uri($"busstrack://outra?codigo={Valid}")));

	[Fact]
	public void OutroEsquema_DevolveNull() =>
		Assert.Null(AppLink.TryGetLoginCode(new Uri($"https://entrar?codigo={Valid}")));

	[Fact]
	public void CodigoCurto_DevolveNull() =>
		Assert.Null(AppLink.TryGetLoginCode(new Uri("busstrack://entrar?codigo=abcdefghij")));

	[Fact]
	public void CodigoComCaracteresEstranhos_DevolveNull() =>
		Assert.Null(AppLink.TryGetLoginCode(new Uri("busstrack://entrar?codigo=Ab3%25-Ab3_-Ab3_-Ab3_-Ab3_-Ab3_-Ab3_-Ab3_-Ab3")));

	[Fact]
	public void SemCodigo_DevolveNull() =>
		Assert.Null(AppLink.TryGetLoginCode(new Uri("busstrack://entrar")));

	[Fact]
	public void OCodigoPodeVirEntreOutrosParametros() =>
		Assert.Equal(Valid, AppLink.TryGetLoginCode(new Uri($"busstrack://entrar?origem=site&codigo={Valid}")));
}

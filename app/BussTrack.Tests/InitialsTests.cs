using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>A letra que aparece no círculo da conta.</summary>
public class InitialsTests
{
	[Theory]
	[InlineData("Maria Silva", "M")]
	[InlineData("  ana", "A")]
	[InlineData("álvaro", "Á")]
	[InlineData("(Zé)", "Z")]
	public void EAPrimeiraLetraDoNomeEmMaiuscula(string name, string expected) =>
		Assert.Equal(expected, Initials.Of(name));

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  ")]
	[InlineData("🚌")]
	public void SemLetraNenhumaNaoHaInicial(string? name) =>
		Assert.Null(Initials.Of(name));
}

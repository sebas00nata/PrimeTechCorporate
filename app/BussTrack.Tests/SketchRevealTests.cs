using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>A linha a desenhar-se: até onde vai a reta, que paragens já se veem e onde está o autocarro.</summary>
public class SketchRevealTests
{
	[Fact]
	public void NoInicioNaoSeVeNada()
	{
		Assert.Equal(0, SketchReveal.LineEnd(0));
		Assert.Equal(0, SketchReveal.BusAt(0.6, 0));
		for (var i = 0; i < 5; i++)
			Assert.Equal(0, SketchReveal.StopShown(i, 5, 0));
	}

	[Theory]
	[InlineData(2)]
	[InlineData(3)]
	[InlineData(5)]
	public void NoFimEstaTudoCompleto(int count)
	{
		Assert.Equal(1, SketchReveal.LineEnd(1));
		Assert.Equal(0.6, SketchReveal.BusAt(0.6, 1), 6);
		for (var i = 0; i < count; i++)
			Assert.Equal(1, SketchReveal.StopShown(i, count, 1), 6);
	}

	[Fact]
	public void AsParagensAparecemPorOrdem()
	{
		for (var t = 0.0; t <= 1; t += 0.02)
			for (var i = 1; i < 5; i++)
				Assert.True(SketchReveal.StopShown(i - 1, 5, t) >= SketchReveal.StopShown(i, 5, t));
	}

	[Fact]
	public void UmaParagemSoApareceDepoisDeARetaLaChegar()
	{
		for (var t = 0.0; t <= 1; t += 0.02)
			for (var i = 0; i < 5; i++)
				if (SketchReveal.StopShown(i, 5, t) > 0)
					Assert.True(SketchReveal.LineEnd(t) >= i / 4.0 - 1e-9);
	}

	[Fact]
	public void OAutocarroNuncaPassaDoFimDaReta()
	{
		for (var t = 0.0; t <= 1; t += 0.02)
			Assert.True(SketchReveal.BusAt(1, t) <= SketchReveal.LineEnd(t));
	}

	[Theory]
	[InlineData(-0.5, 0)]
	[InlineData(1.5, 1)]
	public void ForaDosLimitesFicaNaPonta(double t, double expected)
	{
		Assert.Equal(expected, SketchReveal.LineEnd(t));
		Assert.Equal(expected, SketchReveal.StopShown(0, 5, t));
		Assert.Equal(expected, SketchReveal.BusAt(1, t));
	}
}

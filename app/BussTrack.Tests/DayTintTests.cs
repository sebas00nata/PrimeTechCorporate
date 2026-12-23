using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>A cor de cima do fundo ao longo do dia: a de sempre à tarde, sem saltos e com o texto sempre legível.</summary>
public class DayTintTests
{
	const int MinutesInDay = 24 * 60;

	static (byte R, byte G, byte B) At(int minute) => DayTint.TopAt(TimeSpan.FromMinutes(minute));

	[Fact]
	public void ATardeEACorDeSempre() =>
		Assert.Equal(((byte)0x0A, (byte)0x21, (byte)0x38), DayTint.TopAt(TimeSpan.FromHours(15)));

	[Fact]
	public void ManhaTardeFimDoDiaENoiteSaoDiferentes()
	{
		var colors = new[] { 8.5, 15, 19, 23.5 }.Select(h => DayTint.TopAt(TimeSpan.FromHours(h)));
		Assert.Equal(4, colors.Distinct().Count());
	}

	[Fact]
	public void NuncaSaltaDeUmMinutoParaOOutro()
	{
		for (var minute = 0; minute < MinutesInDay; minute++)
		{
			var a = At(minute);
			var b = At((minute + 1) % MinutesInDay); // inclui 23:59 → 00:00
			Assert.InRange(Math.Abs(a.R - b.R), 0, 2);
			Assert.InRange(Math.Abs(a.G - b.G), 0, 2);
			Assert.InRange(Math.Abs(a.B - b.B), 0, 2);
		}
	}

	[Fact]
	public void OTextoSuaveLeSeSempre()
	{
		var text = Luminance((0xC3, 0xD3, 0xE3)); // BtTextSoft, o texto mais apagado que há sobre o fundo
		for (var minute = 0; minute < MinutesInDay; minute++)
			Assert.True((text + 0.05) / (Luminance(At(minute)) + 0.05) >= 4.5, $"contraste baixo ao minuto {minute}");
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(25)]
	[InlineData(49.5)]
	public void HorasForaDoDiaDaoAVolta(double hours) =>
		Assert.Equal(DayTint.TopAt(TimeSpan.FromHours((hours % 24 + 24) % 24)), DayTint.TopAt(TimeSpan.FromHours(hours)));

	static double Luminance((byte R, byte G, byte B) c)
	{
		static double Channel(byte value)
		{
			var s = value / 255.0;
			return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
		}
		return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
	}
}

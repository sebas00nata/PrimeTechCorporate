namespace BussTrack.Models;

/// <summary>
/// A cor de cima do fundo da app conforme a hora: um pouco mais clara de manhã, a de sempre à tarde,
/// mais anilada ao fim do dia e mais escura à noite. Passa devagar de uma para a outra. Só contas, sem MAUI.
/// </summary>
/// <remarks>A cor de baixo não muda: a barra de vidro usa-a para esbater as listas.</remarks>
public static class DayTint
{
	static readonly (double Hour, byte R, byte G, byte B)[] Keys =
	[
		(0, 0x06, 0x16, 0x26),     // noite
		(5.5, 0x06, 0x16, 0x26),
		(8, 0x0D, 0x2C, 0x48),     // manhã
		(10.5, 0x0D, 0x2C, 0x48),
		(13, 0x0A, 0x21, 0x38),    // tarde: a cor de sempre (BtBgTop)
		(16.5, 0x0A, 0x21, 0x38),
		(18.5, 0x1C, 0x1D, 0x46),  // fim do dia
		(20, 0x1C, 0x1D, 0x46),
		(22.5, 0x06, 0x16, 0x26),  // noite
		(24, 0x06, 0x16, 0x26),
	];

	public static (byte R, byte G, byte B) TopAt(TimeSpan time)
	{
		var hour = (time.TotalHours % 24 + 24) % 24;
		var next = 1;
		while (next < Keys.Length - 1 && Keys[next].Hour <= hour)
			next++;
		var (a, b) = (Keys[next - 1], Keys[next]);
		var t = (hour - a.Hour) / (b.Hour - a.Hour);
		return (Mix(a.R, b.R, t), Mix(a.G, b.G, t), Mix(a.B, b.B, t));
	}

	static byte Mix(byte from, byte to, double t) => (byte)Math.Round(from + (to - from) * t);
}

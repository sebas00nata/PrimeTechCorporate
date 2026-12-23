using System.Globalization;
using System.Xml.Linq;
using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>
/// As cores da app (Colors.xaml) têm contraste que chegue: o texto lê-se à luz do sol e os cartões
/// distinguem-se do fundo. Limites do WCAG: 4,5 para texto, 7 para texto confortável, 3 para contornos.
/// </summary>
public class PaletteTests
{
	static readonly Dictionary<string, string> Colors = XDocument.Load("Colors.xaml")
		.Descendants()
		.Where(e => e.Name.LocalName == "Color")
		.ToDictionary(e => e.Attributes().First(a => a.Name.LocalName == "Key").Value, e => e.Value.Trim());

	const string Day = "a cor do dia"; // o fundo de cima, em todas as horas

	[Theory]
	[InlineData("BtTextPrimary", "BtSurface", 7)]
	[InlineData("BtTextLight", "BtSurface", 7)]
	[InlineData("BtTextSoft", "BtSurface", 7)]
	[InlineData("BtTextSoft", "BtSurfaceFav", 7)]
	[InlineData("BtTextSoft", "BtBgBottom", 7)]
	[InlineData("BtTextSoft", Day, 7)]
	[InlineData("BtAccent", "BtSurface", 7)]
	[InlineData("BtAccent", "BtSurfaceFav", 4.5)]
	[InlineData("BtAccent", Day, 7)]
	[InlineData("BtOnAccent", "BtAccent", 7)]
	[InlineData("BtOnAccent", "BtWarning", 7)]
	[InlineData("BtSuccess", "BtSurface", 7)]
	[InlineData("BtWarning", "BtSurface", 7)]
	[InlineData("BtDanger", "BtSurface", 4.5)]
	[InlineData("BtDanger", Day, 4.5)]
	public void OTextoLeSe(string text, string background, double atLeast) => AssertContrast(text, background, atLeast);

	[Theory]
	[InlineData("BtCardBorder", "BtSurface")]
	[InlineData("BtCardBorder", "BtBgBottom")]
	[InlineData("BtCardBorder", Day)]
	[InlineData("BtFavBorder", "BtSurfaceFav")]
	[InlineData("BtFavBorder", Day)]
	public void OsCartoesDistinguemSeDoFundo(string border, string background) => AssertContrast(border, background, 3);

	static void AssertContrast(string front, string back, double atLeast)
	{
		foreach (var background in Backgrounds(back))
		{
			var contrast = Contrast(Parse(Colors[front]), background);
			Assert.True(contrast >= atLeast, $"{front} sobre {back} {background}: {contrast:0.00} (mínimo {atLeast})");
		}
	}

	static IEnumerable<(byte R, byte G, byte B)> Backgrounds(string name) => name == Day
		? Enumerable.Range(0, 24 * 4).Select(quarter => DayTint.TopAt(TimeSpan.FromMinutes(quarter * 15)))
		: [Parse(Colors[name])];

	static (byte R, byte G, byte B) Parse(string hex)
	{
		var rgb = int.Parse(hex.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		return ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
	}

	internal static double Contrast((byte R, byte G, byte B) a, (byte R, byte G, byte B) b)
	{
		var (light, dark) = (Luminance(a), Luminance(b));
		if (light < dark)
			(light, dark) = (dark, light);
		return (light + 0.05) / (dark + 0.05);
	}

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

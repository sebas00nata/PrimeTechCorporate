using BussTrack.Views;
using SkiaSharp;

namespace BussTrack.Services;

/// <summary>
/// "Aquece" a parte pesada do mapa em segundo plano logo que a app abre: carregar a biblioteca
/// de desenho (SkiaSharp) e criar pela primeira vez os objetos do mapa custa uns segundos.
/// Se isso acontecesse só quando se toca em "Mapa", o ecrã ficava parado esse tempo.
/// </summary>
static class MapWarmUp
{
	public static void Start() => Task.Run(() =>
	{
		try
		{
			// Desenho: superfície, texto, formas e PNG (o que o mapa usa para o fundo e as etiquetas).
			using var surface = SKSurface.Create(new SKImageInfo(64, 64));
			using var paint = new SKPaint { IsAntialias = true, Color = SKColors.White };
			using var font = new SKFont(SKTypeface.Default, 12);
			surface.Canvas.DrawText("BussTrack", 2, 20, font, paint);
			surface.Canvas.DrawCircle(32, 40, 10, paint);
			using var image = surface.Snapshot();
			using var png = image.Encode(SKEncodedImageFormat.Png, 100);
			using var decoded = SKBitmap.Decode(png);

			// Objetos do mapa (camadas e fundo), sem desenhar nada.
			var map = new Mapsui.Map();
			map.Layers.Add(new Mapsui.Tiling.Layers.TileLayer(new BussTrackMapTiles("BussTrack/1.0 (prototipo PAP)")));
			map.Layers.Add(new Mapsui.Layers.MemoryLayer("aquecimento"));
		}
		catch (Exception ex)
		{
			// Aquecer é só uma ajuda: se falhar, o mapa abre na mesma (só mais devagar).
			System.Diagnostics.Debug.WriteLine($"Aquecimento do mapa falhou: {ex.Message}");
		}
	});
}

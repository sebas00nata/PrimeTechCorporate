using BruTile;
using BruTile.Predefined;
using BruTile.Web;
using SkiaSharp;

namespace BussTrack.Views;

/// <summary>
/// Fundo do mapa com as cores do BussTrack. Há duas fontes possíveis:
/// <list type="bullet">
/// <item><b>CARTO Dark Matter</b> (a melhor): mapa já desenhado para fundo escuro e em alta resolução
/// (@2x), só "tingido" com o azul da app. Precisa de uma chave grátis em <see cref="CartoApiKey"/>.</item>
/// <item><b>OpenStreetMap</b> (enquanto não houver chave): o mapa normal, claro, pintado outra vez
/// píxel a píxel com a paleta escura e depois ampliado para o dobro, para não ficar pixelizado.</item>
/// </list>
/// </summary>
sealed class BussTrackMapTiles : IHttpTileSource
{
	/// <summary>
	/// Chave da CARTO: pede-se de graça (sem conta, chega por email) em https://carto.com/basemaps/apikey
	/// e cola-se aqui. Vazia = usa o OpenStreetMap pintado.
	/// </summary>
	public const string CartoApiKey = "";

	static bool UseCarto => CartoApiKey.Length > 0;

	readonly HttpTileSource _source;
	readonly string _cacheFolder;
	readonly Func<byte[], byte[]> _paint;

	/// <param name="userAgent">O OpenStreetMap e a CARTO pedem que cada aplicação se identifique.</param>
	public BussTrackMapTiles(string userAgent)
	{
		if (UseCarto)
		{
			_source = new HttpTileSource(
				new GlobalSphericalMercator(),
				"https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}@2x.png?key=" + Uri.EscapeDataString(CartoApiKey),
				serverNodes: ["a", "b", "c", "d"],
				name: "CARTO Dark Matter com as cores do BussTrack",
				attribution: new BruTile.Attribution("© OpenStreetMap contributors © CARTO", "https://carto.com/attributions"),
				configureHttpRequestMessage: request => request.Headers.UserAgent.ParseAdd(userAgent));
			_cacheFolder = Path.Combine(FileSystem.CacheDirectory, "mapa-carto-v2");
			_paint = MapPalette.TintDarkMatter;
		}
		else
		{
			_source = new HttpTileSource(
				new GlobalSphericalMercator(),
				"https://tile.openstreetmap.org/{z}/{x}/{y}.png",
				name: "OpenStreetMap com as cores do BussTrack",
				attribution: new BruTile.Attribution("© OpenStreetMap contributors", "https://www.openstreetmap.org/copyright"),
				configureHttpRequestMessage: request => request.Headers.UserAgent.ParseAdd(userAgent));
			_cacheFolder = Path.Combine(FileSystem.CacheDirectory, "mapa-busstrack-v4");
			_paint = MapPalette.RecolorOpenStreetMap;
		}
		_ = OldCachesCleanup.Value; // arranca a limpeza (uma só vez), sem ficar à espera
		var folder = _cacheFolder;
		_ = Task.Run(() => DeleteExpiredTiles(folder));
	}

	/// <summary>
	/// Os termos da CARTO não deixam guardar o mapa no telemóvel mais de 30 dias: passado esse tempo,
	/// cada imagem volta a ser descarregada (e as velhas são apagadas ao abrir a app).
	/// </summary>
	static readonly TimeSpan CacheMaxAge = TimeSpan.FromDays(30);

	static bool IsFresh(string file) =>
		File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < CacheMaxAge;

	static void DeleteExpiredTiles(string folder)
	{
		try
		{
			if (!Directory.Exists(folder))
				return;
			foreach (var file in Directory.EnumerateFiles(folder, "*.png", SearchOption.AllDirectories))
			{
				if (!IsFresh(file))
					File.Delete(file);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// Fica para a próxima vez.
		}
	}

	string CachePath(TileIndex index) =>
		Path.Combine(_cacheFolder, index.Level.ToString(), index.Col.ToString(), $"{index.Row}.png");

	// ===== Pré-carregar uma zona =====

	static readonly HttpClient PrefetchClient = new();

	/// <summary>
	/// Descarrega em segundo plano as imagens de uma zona pequena (ex.: Samora Correia), para o mapa
	/// abrir logo sem ficar a carregar. Cuidados, por causa das regras de quem fornece o mapa:
	/// <list type="bullet">
	/// <item>só com a CARTO: o OpenStreetMap proíbe pré-carregar;</item>
	/// <item>só com Wi-Fi, para não gastar os dados móveis de ninguém;</item>
	/// <item>só o que falta ou passou dos 30 dias, duas imagens de cada vez e com pausas
	/// (a CARTO proíbe descarregar "em massa", por isso a zona tem de ser pequena).</item>
	/// </list>
	/// Devolve quantas imagens descarregou.
	/// </summary>
	public async Task<int> PrefetchAsync(double minLat, double minLon, double maxLat, double maxLon,
		int minZoom, int maxZoom, CancellationToken cancellation = default)
	{
		if (!UseCarto)
			return 0;

		var (minX, minY) = Mapsui.Projections.SphericalMercator.FromLonLat(minLon, minLat);
		var (maxX, maxY) = Mapsui.Projections.SphericalMercator.FromLonLat(maxLon, maxLat);
		var extent = new Extent(minX, minY, maxX, maxY);
		var missing = Enumerable.Range(minZoom, maxZoom - minZoom + 1)
			.SelectMany(zoom => Schema.GetTileInfos(extent, zoom))
			.Where(tile => !IsFresh(CachePath(tile.Index)))
			.ToList();

		var downloaded = 0;
		foreach (var batch in missing.Chunk(2))
		{
			if (cancellation.IsCancellationRequested || !OnWifi())
				break;
			try
			{
				var results = await Task.WhenAll(batch.Select(tile => GetTileAsync(PrefetchClient, tile, cancellation)));
				downloaded += results.Count(bytes => bytes is not null);
				await Task.Delay(150, cancellation).ConfigureAwait(false);
			}
			catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
			{
				break; // sem internet ou a app fechou: continua noutro dia
			}
		}
		return downloaded;
	}

	static bool OnWifi()
	{
		var connectivity = Connectivity.Current;
		return connectivity.NetworkAccess == NetworkAccess.Internet
			&& connectivity.ConnectionProfiles.Contains(ConnectionProfile.WiFi);
	}

	public ITileSchema Schema => _source.Schema;
	public string Name => _source.Name;
	public BruTile.Attribution Attribution => _source.Attribution;

	/// <summary>
	/// Pastas de versões antigas do mapa (outras cores ou outra fonte): já não servem, só ocupam espaço.
	/// Se mudares a <see cref="MapPalette"/>, sobe o número da pasta (ex.: "v2" para "v3") e junta a antiga aqui.
	/// </summary>
	static readonly Lazy<Task> OldCachesCleanup = new(() => Task.Run(() =>
	{
		// Sem chave da CARTO, os mapas dela que tenham ficado guardados também têm de ir embora (regras da CARTO).
		string[] oldFolders = UseCarto
			? ["mapa-busstrack-v1", "mapa-busstrack-v2", "mapa-busstrack-v3", "mapa-carto-v1"]
			: ["mapa-busstrack-v1", "mapa-busstrack-v2", "mapa-busstrack-v3", "mapa-carto-v1", "mapa-carto-v2"];
		foreach (var old in oldFolders)
		{
			try
			{
				var folder = Path.Combine(FileSystem.CacheDirectory, old);
				if (Directory.Exists(folder))
					Directory.Delete(folder, recursive: true);
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				// Fica para a próxima vez.
			}
		}
	}));

	public async Task<byte[]?> GetTileAsync(HttpClient httpClient, TileInfo tileInfo, CancellationToken? cancellation)
	{
		var cached = CachePath(tileInfo.Index);

		// 1. Já foi pintado há menos de 30 dias? Usa logo (sem internet e sem voltar a pintar).
		try
		{
			if (IsFresh(cached))
				return await File.ReadAllBytesAsync(cached);
		}
		catch (IOException)
		{
			// Ficheiro estragado ou a ser escrito: volta a ir buscá-lo.
		}

		// 2. Vai buscar e pinta (fora do ecrã, para o mapa não engasgar).
		var original = await _source.GetTileAsync(httpClient, tileInfo, cancellation);
		if (original is null)
			return null;
		var painted = await Task.Run(() => _paint(original));

		// 3. Guarda para a próxima vez.
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(cached)!);
			await File.WriteAllBytesAsync(cached, painted);
		}
		catch (IOException)
		{
			// Sem espaço ou outro problema: não faz mal, só não fica guardado.
		}
		return painted;
	}
}

/// <summary>
/// As cores do fundo do mapa. Para mudar o aspeto basta mexer nas cores abaixo
/// (e depois subir a versão da pasta em <see cref="BussTrackMapTiles"/>).
/// </summary>
static class MapPalette
{
	static readonly SKColor Land = new(0x0A, 0x1C, 0x2E);       // terreno (o fundo)
	static readonly SKColor Building = new(0x1C, 0x3A, 0x56);   // edifícios e contornos
	static readonly SKColor MinorRoad = new(0x4F, 0x75, 0x96);  // ruas e estradas pequenas
	static readonly SKColor MajorRoad = new(0x3C, 0x78, 0xA0);  // estradas nacionais (discreto, para não parecer uma rota)
	static readonly SKColor Water = new(0x0E, 0x5C, 0x96);      // rio Tejo, Sorraia, mar
	static readonly SKColor WaterText = new(0xB8, 0xE2, 0xFF);  // nomes dos rios
	static readonly SKColor Green = new(0x14, 0x55, 0x3A);      // parques, matas, campos
	static readonly SKColor TextDark = new(0xA9, 0xBC, 0xCF);   // linhas finas e texto fraco
	static readonly SKColor TextLight = new(0xF6, 0xFA, 0xFF);  // nomes das terras e das ruas

	// ===== CARTO Dark Matter =====

	/// <summary>
	/// O Dark Matter é todo em cinzentos: cada tom de cinzento passa para o tom de azul com a mesma
	/// "altura" nesta escada (do mais escuro ao mais claro). Os cinzentos intermédios ficam a meio
	/// caminho entre dois degraus, por isso o texto e as linhas continuam suaves.
	/// </summary>
	static readonly (byte Gray, SKColor Color)[] DarkMatterSteps =
	[
		(0, new SKColor(0x06, 0x14, 0x22)),   // o mais escuro (água)
		(24, new SKColor(0x0C, 0x1D, 0x2E)),  // terreno
		(48, Land),                           // edifícios e parques
		(80, new SKColor(0x22, 0x40, 0x5C)),  // ruas
		(120, MinorRoad),                     // estradas principais
		(170, TextDark),                      // texto fraco
		(255, TextLight),                     // nomes das terras
	];

	/// <summary>Tabela já feita: para cada cinzento (0 a 255), a cor final.</summary>
	static readonly Lazy<SKColor[]> DarkMatterTable = new(() => BuildTable(DarkMatterSteps));

	/// <summary>Recebe um PNG do Dark Matter e devolve-o com os cinzentos trocados pelo azul do BussTrack.</summary>
	public static byte[] TintDarkMatter(byte[] png)
	{
		using var decoded = SKBitmap.Decode(png);
		if (decoded is null)
			return png;

		using var bitmap = decoded.Copy(SKColorType.Rgba8888);
		var table = DarkMatterTable.Value;
		var pixels = bitmap.Pixels;
		for (var i = 0; i < pixels.Length; i++)
		{
			var c = pixels[i];
			if (c.Alpha == 0)
				continue;
			var gray = (int)(0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue);
			pixels[i] = table[Math.Clamp(gray, 0, 255)].WithAlpha(c.Alpha);
		}
		bitmap.Pixels = pixels;

		using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
		return data.ToArray();
	}

	// ===== OpenStreetMap =====

	/// <summary>
	/// Escada de claridade do OpenStreetMap: o texto (escuro) fica claro, os edifícios (cinzento,
	/// ~210), o terreno (bege, ~239) e as ruas (branco, 255) passam para os tons escuros do BussTrack.
	/// É contínua de propósito: os píxeis da borda de uma rua (meio branco, meio bege) ficam com a cor
	/// a meio caminho. Antes cada píxel caía numa classe ou noutra e as bordas ficavam aos degraus,
	/// com um contorno escuro aos pontinhos.
	/// </summary>
	static readonly (byte Gray, SKColor Color)[] OpenStreetMapSteps =
	[
		(0, TextLight),     // texto preto
		(150, TextDark),    // linhas finas e texto fraco
		(195, Building),    // contornos das ruas
		(214, Building),    // edifícios
		(228, Land),        // zonas residenciais
		(244, Land),        // terreno
		(255, MinorRoad),   // ruas (branco)
	];

	static readonly Lazy<SKColor[]> OpenStreetMapTable = new(() => BuildTable(OpenStreetMapSteps));

	/// <summary>
	/// Recebe um PNG do OpenStreetMap (256x256) e devolve-o pintado com as cores do BussTrack e
	/// ampliado para 512x512 com suavização. Num telemóvel cada mosaico ocupa uns 670 píxeis do
	/// ecrã: a 256 ficava aos quadradinhos (sobretudo o texto), a 512 fica liso.
	/// </summary>
	public static byte[] RecolorOpenStreetMap(byte[] png)
	{
		using var decoded = SKBitmap.Decode(png);
		if (decoded is null)
			return png;

		using var bitmap = decoded.Copy(SKColorType.Rgba8888);
		var table = OpenStreetMapTable.Value;
		var pixels = bitmap.Pixels;
		for (var i = 0; i < pixels.Length; i++)
		{
			var original = pixels[i];
			if (original.Alpha == 0)
				continue;
			pixels[i] = Map(original, table).WithAlpha(original.Alpha);
		}
		bitmap.Pixels = pixels;

		// Pinta primeiro e só depois amplia: a suavização mistura as cores já certas.
		using var larger = bitmap.Resize(
			new SKImageInfo(bitmap.Width * 2, bitmap.Height * 2, SKColorType.Rgba8888, SKAlphaType.Premul),
			new SKSamplingOptions(SKCubicResampler.Mitchell));
		using var data = (larger ?? bitmap).Encode(SKEncodedImageFormat.Png, 100);
		return data.ToArray();
	}

	/// <summary>
	/// A cor nova de um píxel do OSM: parte da escada de claridade e puxa para a água, o verde ou as
	/// estradas principais conforme o tom do píxel. Tudo aos poucos (sem cortes), para as bordas
	/// continuarem suaves.
	/// </summary>
	static SKColor Map(SKColor c, SKColor[] table)
	{
		int r = c.Red, g = c.Green, b = c.Blue;
		var lightness = (int)(0.299 * r + 0.587 * g + 0.114 * b);
		var color = table[Math.Clamp(lightness, 0, 255)];

		// O texto e as linhas escuras ficam como estão (claros), mesmo que sejam coloridos.
		var notText = Math.Clamp((lightness - 140) / 25.0, 0, 1);
		if (notText == 0)
			return color;

		// Estradas principais (amarelo, laranja e rosa do OSM).
		var major = Math.Clamp((r - b - 30) / 25.0, 0, 1) * notText;
		if (major > 0)
			color = Lerp(color, MajorRoad, major);

		// Verde (parques, matas, relvados).
		var green = Math.Clamp(Math.Min(g - r - 6, g - b - 4) / 16.0, 0, 1) * notText;
		if (green > 0)
			color = Lerp(color, Green, green);

		// Água (o azul claro do OSM, #AAD3DF); os nomes dos rios são um azul mais escuro.
		var water = Math.Clamp(Math.Min(b - r - 12, g - r - 8) / 20.0, 0, 1) * notText;
		if (water > 0)
			color = Lerp(color, Lerp(WaterText, Water, (lightness - 150) / 50.0), water);

		return color;
	}

	/// <summary>Tabela já feita a partir de uma escada: para cada claridade (0 a 255), a cor final.</summary>
	static SKColor[] BuildTable((byte Gray, SKColor Color)[] steps)
	{
		var table = new SKColor[256];
		for (var gray = 0; gray < 256; gray++)
		{
			var upper = Array.FindIndex(steps, s => s.Gray >= gray);
			if (upper <= 0)
			{
				table[gray] = upper < 0 ? steps[^1].Color : steps[0].Color;
				continue;
			}
			var (fromGray, from) = steps[upper - 1];
			var (toGray, to) = steps[upper];
			table[gray] = Lerp(from, to, (gray - fromGray) / (double)(toGray - fromGray));
		}
		return table;
	}

	static SKColor Lerp(SKColor from, SKColor to, double t)
	{
		t = Math.Clamp(t, 0, 1);
		return new SKColor(
			(byte)(from.Red + (to.Red - from.Red) * t),
			(byte)(from.Green + (to.Green - from.Green) * t),
			(byte)(from.Blue + (to.Blue - from.Blue) * t));
	}
}

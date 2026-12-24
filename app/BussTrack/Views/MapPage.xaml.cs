using BussTrack.Models;
using BussTrack.Services;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Limiting;
using Mapsui.Nts;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling.Layers;
using MapColor = Mapsui.Styles.Color;
using MauiColor = Microsoft.Maui.Graphics.Color;
using NtsCoordinate = NetTopologySuite.Geometries.Coordinate;
using NtsLineString = NetTopologySuite.Geometries.LineString;

namespace BussTrack.Views;

public partial class MapPage : TabView
{
	public override string Route => "mapa";
	public override string TabTitle => "Mapa";

	// Enquanto as rotas não carregam, o mapa fica só em Samora Correia.
	const double SamoraMinLatitude = 38.910, SamoraMaxLatitude = 38.952;
	const double SamoraMinLongitude = -8.905, SamoraMaxLongitude = -8.838;

	// Folga à volta das rotas: o mapa deixa ver o percurso todo, mas não sai muito dele.
	const double RouteMarginDegrees = 0.04;

	// Vista inicial: a vila toda, com todas as paragens.
	const double StartLatitude = 38.9299;
	const double StartLongitude = -8.8717;
	const double StartZoom = 14.4;
	const double SamoraMinZoom = 13.8; // só Samora Correia: mais afastado do que isto não deixa
	const double RoutesMinZoom = 9.3;  // com rotas: dá para ver Coruche e Lisboa ao mesmo tempo
	const double StopIconsMinZoom = 12.5; // mais afastado, os ícones de Samora Correia escondem-se
	// Nomes das paragens: na vista do percurso inteiro só aparecem o início, o fim e Samora Correia;
	// os outros aparecem ao aproximar (e mais tarde ainda os de paragens muito juntas).
	const string HomeStopName = TripRequest.HomeStop;
	const double MinorLabelMinZoom = 11.3;
	const double CrowdedLabelMinZoom = 12.5;
	const double CrowdedDistanceKm = 3.0;
	const double SameStopDistanceKm = 0.08; // paragens de linhas diferentes a menos disto são a mesma
	const double MaxZoom = 19.0;       // mais perto do que isto não deixa
	const long CameraMs = 600;         // duração do movimento do mapa ao escolher uma rota
	const double RouteZoom = 15.0;     // ao escolher uma rota, o mapa abre bem perto da linha (nível de rua)
	const double RouteMinZoom = 12.0;  // com uma rota escolhida, pode-se afastar até aqui (sem perder a rua de vista)

	const string StopIdKey = "osmId";
	const string RouteStopKey = "routeStop";

	// Ícone da paragem: quadrado azul de cantos redondos com um autocarro escuro, um brilho
	// em cima e uma sombra suave por baixo (para "levantar" do mapa).
	const string StopIconSvg = """
		svg-content://<svg xmlns="http://www.w3.org/2000/svg" width="40" height="40" viewBox="0 0 40 40">
		  <rect x="4" y="6.5" width="32" height="32" rx="11" fill="#000000" opacity="0.35"/>
		  <rect x="4" y="4" width="32" height="32" rx="11" fill="#1FC8FF" stroke="#04111C" stroke-width="2.5"/>
		  <rect x="7" y="6.5" width="26" height="10" rx="5" fill="#FFFFFF" opacity="0.18"/>
		  <g fill="none" stroke="#04111C" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
		    <rect x="12" y="10" width="16" height="15" rx="3"/>
		    <path d="M12 18h16"/>
		    <path d="M14.5 25v3"/><path d="M25.5 25v3"/>
		  </g>
		  <circle cx="16" cy="21.5" r="1.2" fill="#04111C"/>
		  <circle cx="24" cy="21.5" r="1.2" fill="#04111C"/>
		</svg>
		""";
	const double StopIconScale = 0.85;

	readonly IBusDataService _data;
	readonly MemoryLayer _veilLayer = new("Véu escuro") { Style = null };
	// As linhas das rotas são o que mais pesa no mapa (cada traço custa uns 5–7 ms por imagem).
	// Por isso desenham-se em mosaicos, fora do ecrã (_routeLinesTiles), e ao arrastar só se movem
	// imagens. A cópia ao vivo (_routeLinesLive) só se liga enquanto os mosaicos estão a ser refeitos,
	// ao escolher uma rota (ver ShowLiveRouteLines).
	// Ver planeamento/specs/2026-12-09-mapa-fluido-design.md.
	readonly MemoryLayer _routeLinesLive = new("Rotas (ao vivo)") { Style = null, Enabled = false };
	RasterizingTileLayer _routeLinesTiles; // trocada a cada ShowRoutes (ver ReplaceRouteLinesTiles)
	int _liveLinesToken; // muda sempre que as linhas ao vivo se ligam ou desligam
	long _mapMovingUntil; // até quando (Environment.TickCount64) se considera que o mapa está a mexer
	readonly MemoryLayer _routeStopsLayer = new("Paragens das rotas") { Style = null };
	readonly MemoryLayer _stopsLayer = new("Paragens") { Style = null };
	readonly MemoryLayer _selectedLayer = new("Paragem escolhida") { Style = null };
	readonly MemoryLayer _selectedMarkerLayer = new("Paragem escolhida (por cima)") { Style = null };
	Dictionary<long, MapStop> _stopsById = [];
	IReadOnlyList<MapStop> _samoraStops = [];
	IReadOnlyList<BusRoute> _routes = [];
	IReadOnlyList<BusLine> _timetables = [];
	BusRoute? _selectedRoute;
	int _stopCardAnimation; // muda sempre que o cartão da paragem começa a abrir ou a fechar
	RouteCorridorLimiter? _corridor; // a linha da rota escolhida (null sem rota)
	readonly BussTrackMapTiles _tiles = new("BussTrack/1.0 (prototipo PAP)");

	public MapPage(IBusDataService data)
	{
		// O mapa desenha com a placa gráfica numa SurfaceView. Com a vista por defeito (TextureView),
		// o ecrã ficava à espera de cada desenho do mapa e a app inteira parava vários segundos.
		Mapsui.UI.Maui.MapControl.Backend = Mapsui.UI.Maui.RenderBackend.AndroidSurfaceView;
		InitializeComponent();
		_data = data;

		var map = new Mapsui.Map
		{
			// Cor que aparece enquanto o fundo do mapa ainda está a carregar (igual ao terreno).
			BackColor = MapColor.FromString("#0A1C2E"),
		};
		// Fundo do OpenStreetMap pintado com as cores do BussTrack (ver BussTrackMapTiles.cs).
		map.Layers.Add(new TileLayer(_tiles) { Name = "Mapa BussTrack" });
		map.Layers.Add(_veilLayer);
		// (Só aqui, depois do InitializeComponent: antes disso o Mapsui ainda não tem quem desenhe
		// os mosaicos e a app fecha.)
		_routeLinesTiles = CreateRouteLinesTiles([]);
		map.Layers.Add(_routeLinesTiles);
		map.Layers.Add(_routeLinesLive);
		map.Layers.Add(_selectedLayer);
		map.Layers.Add(_routeStopsLayer);
		map.Layers.Add(_stopsLayer);
		map.Layers.Add(_selectedMarkerLayer); // a paragem escolhida fica por cima de tudo
		map.Widgets.Clear(); // tira as letras de debug/escala por cima do mapa

		// Vistos de longe, os ícones de Samora Correia ficam todos uns por cima dos outros.
		_stopsLayer.MaxVisible = ResolutionForZoom(StopIconsMinZoom);

		LimitTo(map, SamoraMinLatitude, SamoraMinLongitude, SamoraMaxLatitude, SamoraMaxLongitude, SamoraMinZoom);

		map.Navigator.CenterOnAndZoomTo(ToMap(StartLatitude, StartLongitude), ResolutionForZoom(StartZoom));
		map.Info += OnMapInfo;
		SetUpZoomScale(map);

		MapView.Map = map;
	}

	public override void OnTabAppearing()
	{
		_ = EnsurePreparedAsync();
		StartPulse(); // se havia uma paragem escolhida, volta a pulsar
		if (_routes.Count > 0 && _shownFavoritesVersion != FavoriteLines.Version)
		{
			RebuildRouteChips(); // mudaram no Perfil (ou vieram da conta)
			RefreshLinesPanel();
		}
		UpdateNextBus();
		_clock ??= CreateClock();
		_clock.Start();
	}

	IDispatcherTimer? _clock; // acerta o "em 12 min" do cartão de cima (só com o Mapa à vista)

	IDispatcherTimer CreateClock()
	{
		var clock = Dispatcher.CreateTimer();
		clock.Interval = TimeSpan.FromSeconds(20);
		clock.Tick += (_, _) => UpdateNextBus();
		return clock;
	}

	/// <summary>
	/// O cartão de cima: o próximo autocarro a sair de Samora Correia (como no Início) ou, com uma linha
	/// escolhida, a próxima passagem dela, também quando acaba cá.
	/// Pôr num Label o texto que já lá está não faz nada, por isso só mexe no ecrã quando muda o minuto.
	/// </summary>
	void UpdateNextBus()
	{
		if (_timetables.Count == 0)
			return; // os dados ainda não chegaram

		var now = DateTime.Now;
		var trips = _timetables
			.Where(line => _selectedRoute is null || line.Number == _selectedRoute.Number)
			.SelectMany(line => line.Trips)
			.ToList();
		var town = TownDepartures.TownOf(trips, TripRequest.HomeTown);
		var today = _selectedRoute is null
			? TownDepartures.On(trips, now.Date, town)
			: TownDepartures.PassingBy(trips, now.Date, town);
		var next = today.FirstOrDefault(d => d.Time >= now.TimeOfDay);

		var number = _selectedRoute?.Number ?? next?.Trip.LineNumber;
		var route = _routes.FirstOrDefault(r => r.Number == number);
		NextBusNumber.Text = number;
		NextBusNumber.IsVisible = number is not null;
		NextBusIcon.IsVisible = number is null;
		NextBusBadge.BackgroundColor = route is null ? AccentColor : MauiColor.FromArgb(route.Color);

		NextBusPlace.Text = next is null ? town : $"Próximo em {town}";
		NextBusTitle.Text = _selectedRoute?.Name ?? (next is null ? "Linhas da Ribatejana" : $"Para {next.Destination}");
		NextBusDetail.Text =
			next is null ? (_selectedRoute is null ? "Já não há partidas hoje" : today.Count == 0 ? "Hoje não passa" : "Hoje já não passa mais")
			: $"{next.Stop.TimeText} · {TownDepartures.WaitText(next.Time - now.TimeOfDay)}"
				+ (_selectedRoute is null ? "" : (next.Destination == town ? " · termina aqui" : $" · para {next.Destination}"));
		NextBusDetail.TextColor = Theme.Get<MauiColor>(
			next is null ? "BtTextSoft"
			: (next.Time - now.TimeOfDay).TotalMinutes <= 10 ? "BtSuccess"
			: "BtTextPrimary");

		// O TalkBack lê o cartão de uma vez, em vez de um número solto e três textos.
		SemanticProperties.SetDescription(NextBusCard,
			(number is null ? "" : $"Linha {number}. ") + $"{NextBusPlace.Text}: {NextBusTitle.Text}, {NextBusDetail.Text}");
	}

	/// <summary>Uma só vez, de preferência antes de o separador se ver (ver TabHostPage).</summary>
	protected override async Task PrepareAsync()
	{
		// Os dados já vêm lidos em segundo plano (ver MockBusDataService).
		_samoraStops = await _data.GetStopsAsync();
		_routes = await _data.GetRoutesAsync();
		_timetables = await _data.GetTimetablesAsync();
		_stopsById = _samoraStops.ToDictionary(s => s.OsmId);

		// Preparar os ícones e as linhas das rotas demora quase um segundo: faz-se fora do ecrã,
		// para o separador abrir sem parar. Só no fim se entregam ao mapa (no fio do ecrã).
		var samoraStops = _samoraStops;
		var routes = _routes;
		var (stopFeatures, routeFeatures) = await Task.Run(() =>
			(samoraStops.Select(CreateStopFeature).ToList(), BuildRouteFeatures(routes, selected: null)));

		_stopsLayer.Features = stopFeatures;
		LimitToRoutes();
		ShowRoutes(routeFeatures);
		_ = PrefetchSamoraAsync();
	}

	// ===== Pré-carregar Samora Correia =====

	const int PrefetchMinZoom = 13; // da vila inteira…
	const int PrefetchMaxZoom = 16; // …até ao nível de bairro (cerca de 200 imagens)

	/// <summary>
	/// Guarda no telemóvel, em segundo plano, o mapa de Samora Correia, para da próxima vez abrir logo
	/// sem ficar a carregar. As regras (só CARTO, só Wi-Fi, 30 dias) estão em <see cref="BussTrackMapTiles.PrefetchAsync"/>.
	/// </summary>
	async Task PrefetchSamoraAsync()
	{
		await Task.Delay(TimeSpan.FromSeconds(5)); // primeiro o que está à vista
		try
		{
			var count = await Task.Run(() => _tiles.PrefetchAsync(
				SamoraMinLatitude, SamoraMinLongitude, SamoraMaxLatitude, SamoraMaxLongitude,
				PrefetchMinZoom, PrefetchMaxZoom));
			System.Diagnostics.Debug.WriteLine($"[mapa] Samora Correia: {count} imagens pré-carregadas");
		}
		catch (Exception ex)
		{
			// Pré-carregar é só uma ajuda: se falhar, o mapa carrega como sempre.
			System.Diagnostics.Debug.WriteLine($"[mapa] pré-carregar falhou: {ex.Message}");
		}
	}

	// ===== Limites do mapa =====

	/// <summary>O mapa pode sair de Samora Correia, mas só até à zona das rotas (com uma folga).</summary>
	void LimitToRoutes()
	{
		var points = _routes.SelectMany(r => r.Path).ToList();
		if (points.Count == 0)
			return;

		LimitTo(MapView.Map,
			Math.Min(points.Min(p => p.Latitude), SamoraMinLatitude) - RouteMarginDegrees,
			Math.Min(points.Min(p => p.Longitude), SamoraMinLongitude) - RouteMarginDegrees,
			Math.Max(points.Max(p => p.Latitude), SamoraMaxLatitude) + RouteMarginDegrees,
			Math.Max(points.Max(p => p.Longitude), SamoraMaxLongitude) + RouteMarginDegrees,
			RoutesMinZoom);
	}

	/// <summary>
	/// Não deixa arrastar o centro do mapa para fora da caixa indicada nem afastar demasiado.
	/// (Limita o centro e não o ecrã todo: num telemóvel ao alto, um percurso largo como o da
	/// 901 não caberia se o ecrã inteiro tivesse de ficar dentro da caixa.)
	/// </summary>
	static void LimitTo(Mapsui.Map map, double minLat, double minLon, double maxLat, double maxLon, double minZoom)
	{
		var bottomLeft = ToMap(minLat, minLon);
		var topRight = ToMap(maxLat, maxLon);

		map.Navigator.Limiter = new ViewportLimiter();
		map.Navigator.OverridePanBounds = new MRect(bottomLeft.X, bottomLeft.Y, topRight.X, topRight.Y);
		map.Navigator.OverrideZoomBounds = new MMinMax(ResolutionForZoom(MaxZoom), ResolutionForZoom(minZoom));
	}

	// ===== Rotas =====

	/// <summary>As linhas das rotas e as bolinhas das paragens, prontas para entregar ao mapa.</summary>
	sealed record RouteFeatures(List<IFeature> Lines, List<IFeature> Stops);

	/// <summary>
	/// Prepara as rotas e as paragens delas. Sem rota escolhida aparecem todas iguais;
	/// com uma escolhida, essa fica mais grossa e as outras ficam esbatidas.
	/// Não mexe no ecrã, por isso pode correr em segundo plano.
	/// </summary>
	static RouteFeatures BuildRouteFeatures(IReadOnlyList<BusRoute> routes, BusRoute? selected)
	{
		var lines = routes
			.OrderBy(r => r == selected) // a escolhida é desenhada por cima
			.SelectMany(r => CreateRouteLine(r, selected: r == selected, dimmed: selected is not null && r != selected))
			.ToList();

		// Paragens: as da rota escolhida, ou todas (sem repetir as que são de várias linhas).
		// Quando duas ficam muito perto (ex.: Samora Correia e Porto Alto), o nome da segunda
		// só aparece de perto, para os nomes não ficarem uns por cima dos outros.
		var visibleRoutes = selected is null ? routes : [selected];
		var shown = new List<RouteStop>();
		var stops = new List<IFeature>();
		foreach (var (route, stop) in visibleRoutes.SelectMany(r => r.Stops.Select(s => (r, s))))
		{
			// A mesma paragem em várias linhas (mesmo sítio, às vezes com nomes diferentes) só se desenha uma vez.
			if (shown.Any(other => DistanceKm(other, stop) < SameStopDistanceKm))
				continue;

			var labelMinZoom =
				shown.Any(other => DistanceKm(other, stop) < CrowdedDistanceKm) ? CrowdedLabelMinZoom
				: stop == route.Stops[0] || stop == route.Stops[^1] || stop.Name == HomeStopName ? 0
				: MinorLabelMinZoom;
			stops.Add(CreateRouteStopFeature(route, stop, labelMinZoom, emphasized: selected is not null));
			shown.Add(stop);
		}
		return new RouteFeatures(lines, stops);
	}

	/// <summary>Mostra as rotas no mapa e atualiza o cartão de cima (botões e texto).</summary>
	void ShowRoutes(RouteFeatures? prepared = null)
	{
		var features = prepared ?? BuildRouteFeatures(_routes, _selectedRoute);
		ReplaceRouteLinesTiles(features.Lines);
		_routeLinesLive.Features = features.Lines;
		_routeStopsLayer.Features = features.Stops;

		// Com uma rota escolhida, os ícones das paragens de Samora escondem-se para não taparem a rota,
		// e o resto do mapa fica mais escuro para a linha se destacar.
		_stopsLayer.Enabled = _selectedRoute is null;
		FadeVeil(show: _selectedRoute is not null);

		UpdateNextBus();

		// Botões das rotas (as favoritas primeiro) e o painel das linhas (ver MapPage.LinesPanel.cs).
		RebuildRouteChips();
		RefreshLinesPanel();

		// Sem isto as rotas só apareciam depois de mexer no mapa (o RefreshData também faz a camada
		// nova de mosaicos pedir os seus).
		_routeLinesLive.DataHasChanged();
		_routeStopsLayer.DataHasChanged();
		MapView.Map.RefreshData();
		MapView.Map.RefreshGraphics();
	}

	/// <summary>
	/// Toca-se numa rota: o mapa abre com zoom em cima da linha e passa a segui-la.
	/// Tocar outra vez volta a Samora Correia.
	/// </summary>
	void SelectRoute(BusRoute route)
	{
		_selectedRoute = _selectedRoute == route ? null : route;
		ShowRoutes();
		ShowLiveRouteLines(CameraMs); // os mosaicos estão a ser refeitos durante o voo da câmara
		_ = PopAsync(_routeChipViews.GetValueOrDefault(route) as VisualElement);

		var navigator = MapView.Map.Navigator;
		QuietCamera(CameraMs); // escolher uma rota mexe no zoom, mas não mostra a escala
		if (_selectedRoute is null)
		{
			_corridor = null;
			LimitToRoutes();
			navigator.CenterOnAndZoomTo(ToMap(StartLatitude, StartLongitude), ResolutionForZoom(StartZoom), CameraMs, CameraEasing);
			return;
		}

		// Abre já com zoom em cima da linha, na paragem dela mais perto de Samora Correia.
		var home = new RouteStop { Name = HomeStopName, Latitude = StartLatitude, Longitude = StartLongitude };
		var start = _selectedRoute.Stops.MinBy(s => DistanceKm(s, home))!;
		navigator.CenterOnAndZoomTo(ToMap(start.Latitude, start.Longitude), ResolutionForZoom(RouteZoom), CameraMs, CameraEasing);

		// Quando o mapa lá chegar, a vista passa a seguir a linha: arrasta-se ao longo dela e um pouco
		// para os lados, mas a linha nunca sai do ecrã. (Se o limite entrasse logo, o mapa dava um salto.)
		var selected = _selectedRoute;
		var corridor = new RouteCorridorLimiter(selected.Path.Select(p => ToMap(p.Latitude, p.Longitude)).ToList());
		_corridor = corridor; // os botões de zoom já fazem zoom em cima da linha
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(CameraMs + 50), () =>
		{
			if (_selectedRoute != selected)
				return;
			navigator.Limiter = corridor;
			navigator.OverrideZoomBounds = new MMinMax(ResolutionForZoom(MaxZoom), ResolutionForZoom(RouteMinZoom));
		});
	}

	/// <summary>
	/// Ao escolher (ou largar) uma rota, os mosaicos das linhas são deitados fora e refeitos. Para as
	/// linhas não desaparecerem entretanto, durante <paramref name="ms"/> desenham-se ao vivo (pesado,
	/// mas curto e enquanto é a app a mexer a câmara, não o dedo). Os mosaicos só voltam quando a camada
	/// deles acabou de os desenhar (<c>Busy</c> falso duas vezes seguidas), ou ao fim de 5 s no máximo
	/// (num telemóvel lento é melhor ficar mais tempo com as linhas ao vivo do que mostrar buracos).
	/// </summary>
	void ShowLiveRouteLines(long ms)
	{
		var token = ++_liveLinesToken;
		SetLiveRouteLines(true);
		var startedAt = Environment.TickCount64;
		var giveUpAt = startedAt + ms + 5000;
		var quietChecks = 0;
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(ms + 100), CheckTiles);

		void CheckTiles()
		{
			if (token != _liveLinesToken)
				return; // entretanto escolheu-se outra rota (ou saiu-se do separador)
			quietChecks = _routeLinesTiles.Busy ? 0 : quietChecks + 1;
			var now = Environment.TickCount64;
			if (quietChecks >= 2 || now > giveUpAt)
			{
				SetLiveRouteLines(false);
#if ANDROID
				// Para medir no telemóvel: adb logcat -s BussTrack
				Android.Util.Log.Info("BussTrack", quietChecks >= 2
					? $"Mosaicos das rotas prontos {now - startedAt} ms depois do toque"
					: $"Mosaicos das rotas ainda não estavam prontos ao fim de {now - startedAt} ms");
#endif
			}
			else
				Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(60), CheckTiles);
		}
	}

	/// <summary>
	/// Camada de mosaicos nova para as linhas (só em memória). Cada mosaico é uma imagem já pintada
	/// (PNG): ao arrastar só se movem imagens.
	/// Não usar o formato SKP: guarda os traços em vez da imagem, e o telemóvel volta a pintá-los todos
	/// em cada imagem do mapa. Medido no Galaxy A14: 125–165 ms por imagem ao arrastar. No emulador:
	/// ~78 ms com SKP, ~21 ms com PNG (o mesmo que sem linhas), e o zoom também ficou mais lento com SKP.
	/// Depois de mexer aqui, medir com app/medir-mapa.ps1 num telemóvel.
	/// </summary>
	static RasterizingTileLayer CreateRouteLinesTiles(IEnumerable<IFeature> lines) =>
		new(new MemoryLayer("Rotas") { Style = null, Features = lines },
			pixelDensity: (float)Math.Min(DeviceDisplay.Current.MainDisplayInfo.Density, RouteLinesMaxDensity),
			persistentCache: null,
			renderFormat: Mapsui.Rendering.RenderFormat.Png,
			tileSchema: RouteLinesTileSchema.Value)
		{
			Name = "Rotas (mosaicos)",
		};

	/// <summary>
	/// Nitidez dos mosaicos das linhas. Acima de 2 quase não se nota no ecrã, mas cada mosaico ocupa o
	/// dobro da memória e demora mais a pintar, e os telemóveis baratos têm pouca livre.
	/// </summary>
	const double RouteLinesMaxDensity = 2;

	/// <summary>
	/// Troca a camada dos mosaicos por uma nova com estas linhas, no mesmo lugar e com a mesma
	/// opacidade. Limpar a cache da camada antiga não chegava: um mosaico que ainda estivesse a ser
	/// desenhado com as cores antigas entrava na cache já limpa e ficava lá até à rota seguinte.
	/// Assim, os que acabarem atrasados vão para uma cache que já ninguém usa.
	/// </summary>
	void ReplaceRouteLinesTiles(IEnumerable<IFeature> lines)
	{
		var old = _routeLinesTiles;
		_routeLinesTiles = CreateRouteLinesTiles(lines);
		_routeLinesTiles.Opacity = old.Opacity; // as linhas ao vivo podem estar à vista (ver SetLiveRouteLines)
		var layers = MapView.Map.Layers;
		layers.Insert(layers.ToList().IndexOf(old), _routeLinesTiles);
		layers.Remove(old);
	}

	/// <summary>
	/// Mostra as linhas ao vivo ou os mosaicos (nunca os dois, nunca nenhum). Os mosaicos escondem-se
	/// com a opacidade e não com <c>Enabled</c>: uma camada desligada não pede mosaicos, e assim eles
	/// vão sendo feitos enquanto as linhas ao vivo estão à vista.
	/// </summary>
	void SetLiveRouteLines(bool live)
	{
		var tilesOpacity = live ? 0 : 1;
		if (_routeLinesLive.Enabled == live && _routeLinesTiles.Opacity == tilesOpacity)
			return;
		_routeLinesLive.Enabled = live;
		_routeLinesTiles.Opacity = tilesOpacity;
		MapView.Map.RefreshGraphics();
	}

	/// <summary>
	/// Níveis dos mosaicos das linhas: de ¼ em ¼ de zoom (os normais vão de 1 em 1). Um mosaico de um
	/// nível é esticado ou encolhido até ao zoom do ecrã; com níveis inteiros, no zoom 14,4 as linhas
	/// ficavam 32 % mais grossas. De ¼ em ¼ a diferença fica abaixo de 10 % (menos de um píxel).
	/// </summary>
	static readonly Lazy<BruTile.ITileSchema> RouteLinesTileSchema = new(() =>
	{
		const int StepsPerZoom = 4;
		const double World = 20037508.342789244; // metade da largura do mundo, em metros (Web Mercator)
		var schema = new BruTile.Predefined.GlobalSphericalMercator { Name = "Rotas, de ¼ em ¼" };
		schema.Resolutions.Clear();
		for (var level = (int)Math.Floor(RoutesMinZoom - 1) * StepsPerZoom; level <= (int)MaxZoom * StepsPerZoom; level++)
		{
			var zoom = level / (double)StepsPerZoom;
			var tiles = (long)Math.Ceiling(Math.Pow(2, zoom));
			schema.Resolutions[level] = new BruTile.Resolution(level, ResolutionForZoom(zoom),
				left: -World, top: World, matrixWidth: tiles, matrixHeight: tiles);
		}
		return schema;
	});

	/// <summary>Movimento do mapa ao escolher uma rota: arranca e trava devagar.</summary>
	static readonly Mapsui.Animations.Easing CameraEasing = Mapsui.Animations.Easing.SinInOut;

	/// <summary>O botão da rota tocado "salta" (encolhe e volta com ressalto).</summary>
	static async Task PopAsync(VisualElement? chip)
	{
		if (chip is null)
			return;
		chip.Scale = 0.86;
		await chip.ScaleToAsync(1, 320, Easing.SpringOut);
	}

	/// <summary>Pequeno "afundar" do botão quando se toca nele.</summary>
	static async Task PressAsync(VisualElement button)
	{
		button.CancelAnimations();
		await button.ScaleToAsync(0.88, 70, Easing.CubicOut);
		await button.ScaleToAsync(1, 140, Easing.SpringOut);
	}

	View CreateRouteChip(BusRoute route)
	{
		var selected = route == _selectedRoute;
		var routeColor = Microsoft.Maui.Graphics.Color.FromArgb(route.Color);

		var label = new Label
		{
			Text = route.Number,
			Style = Theme.Get<Microsoft.Maui.Controls.Style>("BtToggleText"),
			FontSize = 16,
			TextColor = Theme.Get<Microsoft.Maui.Graphics.Color>("BtOnAccent"),
		};
		var content = new HorizontalStackLayout { Spacing = 6, Children = { label } };
		// A escolhida leva um "×": tocar outra vez tira-a do mapa.
		if (selected)
			content.Children.Add(new Microsoft.Maui.Controls.Image { Source = "ic_close_dark.png", WidthRequest = 14, HeightRequest = 14, VerticalOptions = LayoutOptions.Center });

		var chip = new Border
		{
			Style = Theme.Get<Microsoft.Maui.Controls.Style>("BtToggle"),
			Padding = new Thickness(14, 8),
			// Todas na cor da linha; a escolhida tem o contorno branco, como a linha dela no mapa.
			BackgroundColor = routeColor,
			Stroke = selected ? Microsoft.Maui.Graphics.Colors.White : routeColor,
			StrokeThickness = 3,
			Content = content,
		};
		SemanticProperties.SetDescription(chip, selected
			? $"Linha {route.Number}, no mapa. Tocar para a tirar"
			: $"Ver a linha {route.Number} no mapa");

		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => SelectRoute(route);
		PressFeedback.SetIsEnabled(chip, false); // o Mapa fica sem animações novas, para não perder fluidez
		chip.GestureRecognizers.Add(tap);
		return chip;
	}

	/// <summary>
	/// A linha da rota pelas estradas: um contorno escuro por baixo e a cor da rota por cima.
	/// A rota escolhida fica bem mais grossa, com o contorno branco e um "brilho" à volta; as outras
	/// quase desaparecem. (Cada traço custa tempo a desenhar: não juntar mais.)
	/// </summary>
	static IEnumerable<IFeature> CreateRouteLine(BusRoute route, bool selected, bool dimmed)
	{
		var coordinates = route.Path
			.Select(p => ToMap(p.Latitude, p.Longitude))
			.Select(p => new NtsCoordinate(p.X, p.Y))
			.ToArray();

		var color = MapColor.FromString(route.Color);
		var feature = new GeometryFeature(new NtsLineString(coordinates));
		if (selected)
		{
			// Brilho: a cor da rota, larga e transparente, por baixo de tudo (duas camadas, para esbater).
			// A transparência vai no Opacity do estilo: com a transparência na própria cor do traço,
			// o Mapsui desenhava uma faixa cinzenta opaca.
			feature.Styles.Add(new VectorStyle { Line = RoundPen(color, 30), Opacity = 0.12f });
			feature.Styles.Add(new VectorStyle { Line = RoundPen(color, 20), Opacity = 0.22f });
		}
		feature.Styles.Add(new VectorStyle
		{
			Line = RoundPen(selected ? MapColor.White : MapColor.FromString("#04111C"), selected ? 14 : 8),
			Opacity = selected ? 1f : dimmed ? 0.1f : 0.9f,
		});
		feature.Styles.Add(new VectorStyle
		{
			Line = RoundPen(color, selected ? 9 : 5),
			Opacity = dimmed ? 0.18f : 1f,
		});
		return [feature];
	}

	/// <summary>Traço com as pontas e as curvas redondas (sem "bicos" nas esquinas das ruas).</summary>
	static Pen RoundPen(MapColor color, double width) => new(color, width)
	{
		PenStrokeCap = PenStrokeCap.Round,
		StrokeJoin = StrokeJoin.Round,
	};

	/// <summary>
	/// Véu escuro por cima do fundo do mapa (e por baixo das rotas): com uma rota escolhida,
	/// o resto do mapa fica mais escuro e a linha salta à vista.
	/// </summary>
	/// <summary>O véu escurece (ou clareia) aos poucos, em vez de aparecer de repente.</summary>
	void FadeVeil(bool show)
	{
		const string name = "veu";
		var veil = MapVeil.Value;
		var style = veil.Styles.First();
		this.AbortAnimation(name);
		if (show && _veilLayer.Features.Count() == 0)
		{
			style.Opacity = 0;
			_veilLayer.Features = [veil];
			_veilLayer.DataHasChanged();
		}

		var from = style.Opacity;
		var to = show ? 1f : 0f;
		new Animation(t =>
		{
			style.Opacity = (float)(from + (to - from) * t);
			Redraw(style);
		}, 0, 1, Easing.SinInOut).Commit(this, name, 16, 350, finished: (_, cancelled) =>
		{
			if (!show && !cancelled)
			{
				_veilLayer.Features = [];
				_veilLayer.DataHasChanged();
				MapView.Map.RefreshData();
			}
		});
	}

	static readonly Lazy<IFeature> MapVeil = new(() =>
	{
		const double World = 20037508; // limites do mapa do mundo, em metros (Web Mercator)
		var ring = new NetTopologySuite.Geometries.LinearRing(
		[
			new NtsCoordinate(-World, -World), new NtsCoordinate(World, -World),
			new NtsCoordinate(World, World), new NtsCoordinate(-World, World),
			new NtsCoordinate(-World, -World),
		]);
		var veil = new GeometryFeature(new NetTopologySuite.Geometries.Polygon(ring));
		veil.Styles.Add(new VectorStyle
		{
			Fill = new Mapsui.Styles.Brush(MapColor.FromArgb(110, 4, 10, 18)),
			Outline = null,
		});
		return veil;
	});

	/// <summary>
	/// Paragem da rota: bolinha branca com a cor da rota e o nome da localidade por cima.
	/// O nome só aparece a partir do zoom <paramref name="labelMinZoom"/> (0 = sempre).
	/// Com <paramref name="emphasized"/> (rota escolhida) a bolinha e o nome ficam maiores.
	/// </summary>
	static PointFeature CreateRouteStopFeature(BusRoute route, RouteStop stop, double labelMinZoom, bool emphasized = false)
	{
		var feature = new PointFeature(ToMap(stop.Latitude, stop.Longitude));
		feature[RouteStopKey] = stop.Name;
		feature.Styles.Add(new SymbolStyle
		{
			SymbolType = SymbolType.Ellipse,
			SymbolScale = emphasized ? 0.8 : 0.55,
			Fill = new Mapsui.Styles.Brush(MapColor.White),
			Outline = new Pen(MapColor.FromString(route.Color), emphasized ? 6 : 4),
		});
		feature.Styles.Add(new LabelStyle
		{
			// Letra branca sobre preto, com o contorno na cor da rota: lê-se por cima de qualquer coisa.
			Text = stop.Name,
			ForeColor = MapColor.White,
			BackColor = new Mapsui.Styles.Brush(MapColor.FromString("#050E19")),
			// (Com letra 12 o espaço entre as letras ficava torto, ex.: "Samo ra Co rre ia".)
			Font = new Mapsui.Styles.Font { Size = emphasized ? 14 : 13, Bold = true },
			CornerRounding = 7, // etiqueta em forma de pastilha
			BorderColor = MapColor.FromString(route.Color),
			BorderThickness = 2,
			Offset = new Mapsui.Styles.Offset(0, emphasized ? -24 : -20),
			MaxVisible = labelMinZoom > 0 ? ResolutionForZoom(labelMinZoom) : double.MaxValue,
		});
		return feature;
	}

	/// <summary>Distância aproximada em linha reta (chega para saber se duas paragens estão "perto").</summary>
	static double DistanceKm(RouteStop a, RouteStop b)
	{
		var dLat = (a.Latitude - b.Latitude) * 111.0;
		var dLon = (a.Longitude - b.Longitude) * 111.0 * Math.Cos(a.Latitude * Math.PI / 180);
		return Math.Sqrt(dLat * dLat + dLon * dLon);
	}

	// ===== Toques no mapa =====

	const long FocusMs = 450;           // o mapa desliza até à paragem tocada
	const double StopFocusZoom = 16.0;  // paragens de Samora Correia: aproxima até aqui (se estiver mais longe)
	const double StopAboveCenter = 70;  // a paragem fica este tanto (em pontos do ecrã) acima do centro, para o cartão não a tapar
	const double CloseDragDistance = 70; // arrastar o cartão mais do que isto para baixo fecha-o

	/// <summary>
	/// Toque no mapa: numa paragem mostra o cartão dela; fora das paragens fecha o cartão (se estiver aberto).
	/// </summary>
	void OnMapInfo(object? sender, MapInfoEventArgs e)
	{
		var mapInfo = e.GetMapInfo([_stopsLayer, _routeStopsLayer]);
		if (mapInfo.Feature?[StopIdKey] is long id && _stopsById.TryGetValue(id, out var stop))
			ShowStop(stop);
		else if (mapInfo.Feature?[RouteStopKey] is string name)
			ShowRouteStop(name);
		else if (LinesPanel.IsVisible)
			_ = CloseLinesPanelAsync(); // tocar no mapa fecha o painel das linhas
		else if (_scaleWanted)
			HideZoomScale(); // tocar no mapa fecha a escala
		else if (StopCard.IsVisible)
			_ = CloseStopCardAsync();
	}

	/// <summary>Paragem de Samora Correia: rua e o que tem (abrigo, banco).</summary>
	void ShowStop(MapStop stop)
	{
		var chips = new List<View>();
		if (stop.HasShelter)
			chips.Add(CreateStopChip("Abrigo", AccentColor));
		if (stop.HasBench)
			chips.Add(CreateStopChip("Banco", AccentColor));
		if (chips.Count == 0)
			chips.Add(CreateStopChip("Sem abrigo", Theme.Get<MauiColor>("BtTextSoft")));

		ShowStopCard(stop.Name, stop.Street ?? "Samora Correia", AccentColor, chips, note: null,
			stop.Latitude, stop.Longitude,
			marker: new ImageStyle { Image = StopIconSvg }, markerScale: StopIconScale,
			minZoom: StopFocusZoom);
	}

	/// <summary>
	/// Paragem de uma rota: mostra as linhas que lá param e as próximas horas de hoje.
	/// Junta as paragens de todas as linhas que ficam no mesmo sítio (ex.: "Porto Alto" e "Porto Alto (Lidl)").
	/// </summary>
	void ShowRouteStop(string name)
	{
		var stop = _routes.SelectMany(r => r.Stops).FirstOrDefault(s => s.Name == name);
		if (stop is null)
			return;

		var here = _routes
			.SelectMany(r => r.Stops.Where(s => DistanceKm(s, stop) < SameStopDistanceKm).Select(s => (Route: r, s.Name)))
			.ToList();
		var routes = here.Select(x => x.Route).Distinct().ToList();
		var lines = routes.Count == 1
			? $"Linha {routes[0].Number} · {routes[0].Name}"
			: $"Linhas {string.Join(", ", routes.SkipLast(1).Select(r => r.Number))} e {routes[^1].Number}";

		// A cor é a da rota escolhida (se esta paragem for dela) ou a da primeira linha que lá para.
		var route = _selectedRoute is not null && routes.Contains(_selectedRoute) ? _selectedRoute : routes[0];
		var color = MauiColor.FromArgb(route.Color);

		var next = NextBuses(here.Select(x => (x.Route.Number, x.Name)).ToList());
		var withLine = routes.Count > 1;
		var now = DateTime.Now.TimeOfDay;
		var chips = next
			.Select((bus, i) =>
			{
				var lineColor = MauiColor.FromArgb(_routes.First(r => r.Number == bus.LineNumber).Color);
				var text = withLine ? $"{bus.LineNumber} · {bus.TimeText}" : bus.TimeText;
				// O primeiro autocarro fica em destaque, com quanto tempo falta.
				return i == 0
					? CreateStopChip($"{text} · {TownDepartures.WaitText(bus.Time - now)}", lineColor, highlighted: true)
					: CreateStopChip(text, lineColor);
			})
			.ToList();

		ShowStopCard(name, lines, color, chips,
			note: next.Count == 0 ? "Hoje já não passam autocarros aqui." : null,
			stop.Latitude, stop.Longitude,
			marker: new SymbolStyle
			{
				SymbolType = SymbolType.Ellipse,
				Fill = new Mapsui.Styles.Brush(MapColor.White),
				Outline = new Pen(MapColor.FromString(route.Color), 6),
			},
			markerScale: 0.8,
			minZoom: null);
	}

	/// <summary>
	/// As próximas 3 passagens de hoje, tiradas dos horários. Recebe pares (linha, nome da paragem nessa linha),
	/// porque a mesma paragem pode ter nomes diferentes em linhas diferentes. As regras dos dias são as do
	/// Início: feriados e férias contam.
	/// </summary>
	List<(string LineNumber, string TimeText, TimeSpan Time)> NextBuses(IReadOnlyList<(string LineNumber, string StopName)> stops)
	{
		var date = DateTime.Today;
		var days = SchoolCalendar.ServiceDaysFor(date);
		var period = SchoolCalendar.For(date);
		var now = DateTime.Now.TimeOfDay;
		var numbers = stops.Select(s => s.LineNumber).ToHashSet();

		return _timetables
			.Where(line => numbers.Contains(line.Number))
			.SelectMany(line => line.Trips)
			.Where(trip => trip.Days == days && trip.RunsOn(date, period))
			.SelectMany(trip => trip.Stops
				.Where(s => s.Time >= now && stops.Contains((trip.LineNumber, s.Name)))
				.Select(s => (trip.LineNumber, s.TimeText, s.Time)))
			.DistinctBy(x => (x.LineNumber, x.Time)) // autocarros "período escolar" e "fora" à mesma hora
			.OrderBy(x => x.Time)
			.Take(3)
			.ToList();
	}

	static MauiColor AccentColor => Theme.Get<MauiColor>("BtAccent");

	/// <summary>
	/// Pastilha do cartão: uma bolinha com a cor e o texto. Em destaque (o próximo autocarro)
	/// fica toda pintada com a cor da linha e com letra escura.
	/// </summary>
	static View CreateStopChip(string text, MauiColor color, bool highlighted = false)
	{
		var content = new HorizontalStackLayout { Spacing = 7 };
		if (!highlighted)
		{
			content.Children.Add(new Border
			{
				WidthRequest = 8,
				HeightRequest = 8,
				StrokeThickness = 0,
				StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
				BackgroundColor = color,
				VerticalOptions = LayoutOptions.Center,
			});
		}
		content.Children.Add(new Label
		{
			Text = text,
			FontFamily = "OpenSansSemibold",
			FontAttributes = FontAttributes.Bold,
			FontSize = 14,
			TextColor = Theme.Get<MauiColor>(highlighted ? "BtOnAccent" : "BtTextLight"),
			VerticalOptions = LayoutOptions.Center,
		});

		return new Border
		{
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
			StrokeThickness = highlighted ? 0 : 1,
			Stroke = Theme.Get<MauiColor>("BtCardBorder"),
			BackgroundColor = highlighted ? color : MauiColor.FromArgb("#66050E19"),
			Padding = new Thickness(11, 6),
			Margin = new Thickness(0, 0, 8, 8),
			Content = content,
		};
	}

	/// <summary>
	/// Abre (ou troca) o cartão da paragem, leva o mapa até ela e marca-a no mapa.
	/// <paramref name="minZoom"/>: se o mapa estiver mais afastado do que isto, aproxima (null = não mexe no zoom).
	/// </summary>
	void ShowStopCard(string title, string subtitle, MauiColor color, IReadOnlyList<View> chips, string? note,
		double latitude, double longitude, IStyle marker, double markerScale, double? minZoom)
	{
		if (LinesPanel.IsVisible)
			_ = CloseLinesPanelAsync(); // o painel tapava o cartão

		var wasVisible = StopCard.IsVisible;
		var animation = ++_stopCardAnimation;
		StopCard.IsVisible = true;

		void Fill()
		{
			StopNameLabel.Text = title;
			StopStreetLabel.Text = subtitle;
			StopBadge.BackgroundColor = color;
			StopChips.Children.Clear();
			foreach (var chip in chips)
				StopChips.Children.Add(chip);
			StopNoteLabel.Text = note;
			StopNoteLabel.IsVisible = note is not null;
		}
		_ = AnimateStopCardInAsync(animation, wasVisible, Fill);

		var point = ToMap(latitude, longitude);
		FocusMapOn(point, minZoom);
		SelectOnMap(point, marker, markerScale, MapColor.FromString(color.ToArgbHex()));
	}

	/// <summary>
	/// O mapa desliza (e aproxima, se for preciso) até a paragem ficar um pouco acima do meio do ecrã,
	/// na zona que o cartão de baixo não tapa.
	/// </summary>
	void FocusMapOn(MPoint point, double? minZoom)
	{
		var navigator = MapView.Map.Navigator;
		var resolution = navigator.Viewport.Resolution;
		if (minZoom is double zoom)
			resolution = Math.Min(resolution, ResolutionForZoom(zoom));
		var center = new MPoint(point.X, point.Y - StopAboveCenter * resolution);
		QuietCamera(FocusMs);
		navigator.CenterOnAndZoomTo(center, resolution, FocusMs, Mapsui.Animations.Easing.CubicOut);
	}

	// ----- O cartão a entrar e a sair -----

	/// <summary>
	/// Cartão fechado: sobe do fundo com um pequeno ressalto. Cartão já aberto (outra paragem):
	/// o conteúdo antigo sai para cima e o novo entra. Nos dois casos o conteúdo aparece em cascata
	/// (título, depois as pastilhas uma a uma).
	/// </summary>
	async Task AnimateStopCardInAsync(int animation, bool wasVisible, Action fill)
	{
		StopCard.CancelAnimations();
		if (wasVisible)
		{
			await Task.WhenAll(
				StopHeader.FadeToAsync(0, 90, Easing.SinIn),
				StopHeader.TranslateToAsync(0, -8, 90, Easing.SinIn),
				StopChips.FadeToAsync(0, 90, Easing.SinIn),
				StopNoteLabel.FadeToAsync(0, 90, Easing.SinIn));
			if (animation != _stopCardAnimation)
				return;
			fill();
			// Se estava a meio de ser arrastado, volta ao sítio; e "respira" para se ver que mudou.
			_ = StopCard.TranslateToAsync(0, 0, 220, Easing.CubicOut);
			StopCard.Scale = 0.97;
			_ = StopCard.ScaleToAsync(1, 320, Easing.SpringOut);
		}
		else
		{
			fill();
			StopCard.Opacity = 0;
			StopCard.Scale = 0.94;
			StopCard.TranslationY = 160;
			_ = StopCard.FadeToAsync(1, 180, Easing.SinOut);
			_ = StopCard.ScaleToAsync(1, 380, Easing.CubicOut);
			_ = StopCard.TranslateToAsync(0, 0, 480, Easing.SpringOut);
		}
		await RevealStopCardContentAsync(animation);
	}

	async Task RevealStopCardContentAsync(int animation)
	{
		var chips = StopChips.Children.OfType<VisualElement>().ToList();
		StopHeader.Opacity = 0;
		StopHeader.TranslationY = 10;
		StopBadge.Scale = 0.5;
		StopBadge.Rotation = -15;
		StopChips.Opacity = 1;
		foreach (var chip in chips)
		{
			chip.Opacity = 0;
			chip.Scale = 0.7;
		}
		StopNoteLabel.Opacity = 0;

		_ = StopHeader.FadeToAsync(1, 200, Easing.SinOut);
		_ = StopHeader.TranslateToAsync(0, 0, 280, Easing.CubicOut);
		_ = StopBadge.ScaleToAsync(1, 450, Easing.SpringOut);
		_ = StopBadge.RotateToAsync(0, 450, Easing.SpringOut);

		await Motion.Pause(110);
		foreach (var chip in chips)
		{
			if (animation != _stopCardAnimation)
				return;
			_ = chip.FadeToAsync(1, 160, Easing.SinOut);
			_ = chip.ScaleToAsync(1, 320, Easing.SpringOut);
			await Motion.Pause(55);
		}
		if (animation == _stopCardAnimation)
			await StopNoteLabel.FadeToAsync(1, 220, Easing.SinOut);
	}

	void OnCloseStopCard(object? sender, TappedEventArgs e) => _ = CloseStopCardAsync();

	/// <summary>O cartão desce e desaparece; a marca da paragem no mapa encolhe.</summary>
	async Task CloseStopCardAsync()
	{
		ClearSelectionOnMap();

		var animation = ++_stopCardAnimation;
		StopCard.CancelAnimations();
		await Task.WhenAll(
			StopCard.FadeToAsync(0, 180, Easing.SinIn),
			StopCard.TranslateToAsync(0, Math.Max(StopCard.TranslationY, 0) + 140, 240, Easing.CubicIn));

		// Só esconde se entretanto não se tocou noutra paragem.
		if (animation == _stopCardAnimation)
		{
			StopCard.IsVisible = false;
			StopCard.TranslationY = 0;
		}
	}

	/// <summary>
	/// Arrastar o cartão: para baixo segue o dedo; para cima resiste (mexe só um bocadinho).
	/// Ao largar, se desceu o suficiente fecha, senão volta ao sítio com um ressalto.
	/// </summary>
	void OnStopCardPanned(object? sender, PanUpdatedEventArgs e)
	{
		switch (e.StatusType)
		{
			case GestureStatus.Started:
				StopCard.CancelAnimations();
				break;
			case GestureStatus.Running:
				StopCard.TranslationY = e.TotalY > 0 ? e.TotalY : e.TotalY / 5;
				break;
			case GestureStatus.Completed:
			case GestureStatus.Canceled:
				if (StopCard.TranslationY > CloseDragDistance)
					_ = CloseStopCardAsync();
				else
					_ = StopCard.TranslateToAsync(0, 0, 300, Easing.SpringOut);
				break;
		}
	}

	// ----- A paragem escolhida no mapa -----

	// Marca da paragem escolhida: um anel com a cor da linha, dois "sinais" que se expandem e desaparecem
	// (como um radar) e, por cima de tudo, a própria paragem um pouco maior. As animações usam o relógio
	// do ecrã (MAUI) e em cada passo só se redesenha o mapa.
	const string PopAnimation = "paragemAparece";
	const string PulseAnimation = "paragemPulso";
	const string OutAnimation = "paragemDesaparece";
	const double RingScale = 1.25;
	SymbolStyle? _ring, _pulseA, _pulseB;
	IStyle? _marker;
	double _markerScale;

	void SelectOnMap(MPoint point, IStyle marker, double markerScale, MapColor color)
	{
		this.AbortAnimation(PopAnimation);
		this.AbortAnimation(PulseAnimation);
		this.AbortAnimation(OutAnimation);

		_ring = new SymbolStyle
		{
			SymbolType = SymbolType.Ellipse,
			SymbolScale = 0,
			Fill = new Mapsui.Styles.Brush(MapColor.FromArgb(80, color.R, color.G, color.B)),
			Outline = new Pen(color, 3),
		};
		_pulseA = CreatePulseStyle(color);
		_pulseB = CreatePulseStyle(color);
		_marker = marker;
		_markerScale = markerScale;
		SetSymbolScale(marker, markerScale * 0.8);

		var halo = new PointFeature(point);
		halo.Styles.Add(_pulseA);
		halo.Styles.Add(_pulseB);
		halo.Styles.Add(_ring);
		_selectedLayer.Features = [halo];
		var top = new PointFeature(point);
		top.Styles.Add(marker);
		_selectedMarkerLayer.Features = [top];
		MapView.Map.RefreshData();

		// O anel e a paragem crescem com um pequeno ressalto.
		var ring = _ring;
		new Animation(t =>
		{
			ring.SymbolScale = RingScale * t;
			SetSymbolScale(marker, markerScale * (0.8 + 0.45 * t));
			Redraw(ring, marker);
		}, 0, 1, Easing.SpringOut).Commit(this, PopAnimation, 16, 450);

		StartPulse();
	}

	static SymbolStyle CreatePulseStyle(MapColor color) => new()
	{
		SymbolType = SymbolType.Ellipse,
		SymbolScale = 0,
		Fill = new Mapsui.Styles.Brush(MapColor.FromArgb(60, color.R, color.G, color.B)),
		Outline = new Pen(color, 2),
		Opacity = 0,
	};

	/// <summary>Os dois sinais, desfasados meio ciclo, repetem enquanto a paragem estiver escolhida.</summary>
	void StartPulse()
	{
		if (_pulseA is not { } a || _pulseB is not { } b)
			return;
		this.AbortAnimation(PulseAnimation);
		new Animation(t =>
		{
			// Com o mapa a mexer (dedo ou câmara) o pulsar fica parado onde está: mudar os estilos obriga
			// o mapa a refazê-los em cada imagem, e isso tornava o arrastar mais lento.
			if (Environment.TickCount64 < _mapMovingUntil)
				return;
			SetPulse(a, t);
			SetPulse(b, (t + 0.5) % 1);
			Redraw(a, b);
		}, 0, 1, Easing.Linear).Commit(this, PulseAnimation, 33, 1800, repeat: () => _pulseA == a);

		static void SetPulse(SymbolStyle pulse, double t)
		{
			var grow = 1 - Math.Pow(1 - t, 3); // depressa no início, devagar no fim
			pulse.SymbolScale = RingScale * (1 + 1.4 * grow);
			pulse.Opacity = (float)(0.7 * (1 - t));
		}
	}

	/// <summary>A marca encolhe e desaparece; no fim sai do mapa.</summary>
	void ClearSelectionOnMap()
	{
		this.AbortAnimation(PopAnimation);
		this.AbortAnimation(PulseAnimation);
		if (_ring is not { } ring || _marker is not { } marker)
			return;
		var (a, b, markerScale) = (_pulseA!, _pulseB!, _markerScale);
		_ring = _pulseA = _pulseB = null;
		_marker = null;

		var startA = a.Opacity;
		var startB = b.Opacity;
		new Animation(t =>
		{
			ring.SymbolScale = RingScale * (1 - t);
			SetSymbolScale(marker, markerScale * (1.25 - 0.25 * t));
			marker.Opacity = (float)(1 - t);
			a.Opacity = (float)(startA * (1 - t));
			b.Opacity = (float)(startB * (1 - t));
			Redraw(ring, marker, a, b);
		}, 0, 1, Easing.CubicIn).Commit(this, OutAnimation, 16, 200, finished: (_, cancelled) =>
		{
			if (cancelled)
				return; // já se escolheu outra paragem: essa substitui a marca
			_selectedLayer.Features = [];
			_selectedMarkerLayer.Features = [];
			MapView.Map.RefreshData();
		});
	}

	/// <summary>Avisa o mapa de que estes estilos mudaram e redesenha (sem voltar a ler as camadas).</summary>
	void Redraw(params IStyle[] styles)
	{
		foreach (var style in styles)
			style.Modified();
		MapView.Map.RefreshGraphics();
	}

	/// <summary>Muda o tamanho de um ícone (imagem) ou de um símbolo (círculo): são tipos de estilo diferentes.</summary>
	static void SetSymbolScale(IStyle style, double scale)
	{
		if (style is SymbolStyle symbol)
			symbol.SymbolScale = scale;
		else if (style is BasePointStyle point)
			point.SymbolScale = scale;
	}

	public override void OnTabDisappearing()
	{
		_clock?.Stop();
		HideZoomScale(instantly: true);
		this.AbortAnimation(PulseAnimation); // noutro separador não vale a pena gastar bateria
		// A meio de um voo da câmara: volta já aos mosaicos (o atraso de ShowLiveRouteLines fica sem efeito).
		_liveLinesToken++;
		SetLiveRouteLines(false);
	}

	// ===== Contas do mapa =====

	static PointFeature CreateStopFeature(MapStop stop)
	{
		var feature = new PointFeature(ToMap(stop.Latitude, stop.Longitude));
		feature[StopIdKey] = stop.OsmId;
		feature.Styles.Add(new ImageStyle
		{
			Image = StopIconSvg,
			SymbolScale = StopIconScale,
		});
		return feature;
	}

	static MPoint ToMap(double latitude, double longitude)
	{
		var (x, y) = SphericalMercator.FromLonLat(longitude, latitude);
		return new MPoint(x, y);
	}

	/// <summary>Tamanho de cada pixel (em metros) para um nível de zoom do OpenStreetMap.</summary>
	static double ResolutionForZoom(double zoom) => 156543.03392804097 / Math.Pow(2, zoom);
}

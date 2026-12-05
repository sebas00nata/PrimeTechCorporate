using System.Text.Json;
using System.Text.Json.Serialization;
using BussTrack.Models;

namespace BussTrack.Services;

/// <summary>
/// Dados de exemplo para o protótipo (paragens do documento do projeto).
/// Os ficheiros de Resources/Raw são lidos fora do ecrã (numa tarefa à parte) e só uma vez:
/// lê-los no fio principal deixava a aplicação parada uns 10 segundos ao abrir o Mapa.
/// </summary>
public class MockBusDataService : IBusDataService
{
	public Task<IReadOnlyList<FavoriteTrip>> GetFavoritesAsync()
	{
		IReadOnlyList<FavoriteTrip> favorites =
		[
			new FavoriteTrip { LineNumber = "101", Title = "Casa → Escola", StopName = "Largo da Câmara", MinutesUntilArrival = 4 },
		];
		return Task.FromResult(favorites);
	}

	public Task<IReadOnlyList<NearbyStop>> GetNearbyStopsAsync()
	{
		IReadOnlyList<NearbyStop> stops =
		[
			new NearbyStop { Name = "Largo da Câmara", DistanceMeters = 150, Lines = ["101", "205"], MinutesUntilNextBus = 2 },
			new NearbyStop { Name = "Escola Secundária", DistanceMeters = 400, Lines = ["205"], MinutesUntilNextBus = 7 },
			new NearbyStop { Name = "Centro de Saúde", DistanceMeters = 650, Lines = ["15"], MinutesUntilNextBus = 12 },
		];
		return Task.FromResult(stops);
	}

	// Cada ficheiro só é lido uma vez: quem pedir a seguir recebe a mesma tarefa (já acabada ou ainda a ler).
	Task<IReadOnlyList<MapStop>>? _stops;
	Task<IReadOnlyList<BusLine>>? _timetables;
	Task<IReadOnlyList<BusRoute>>? _routes;

	/// <summary>
	/// Paragens reais de Samora Correia, tiradas do OpenStreetMap e guardadas em
	/// Resources/Raw/paragens_samora_correia.json.
	/// </summary>
	public Task<IReadOnlyList<MapStop>> GetStopsAsync() => _stops ??= Task.Run(LoadStopsAsync);

	/// <summary>
	/// Horários reais da Ribatejana, passados dos PDFs do site deles para
	/// Resources/Raw/horarios_ribatejana.json.
	/// </summary>
	public Task<IReadOnlyList<BusLine>> GetTimetablesAsync() => _timetables ??= Task.Run(LoadTimetablesAsync);

	/// <summary>
	/// Percursos das linhas (901, 903, 902, 919 e 942), calculados pelas estradas do OpenStreetMap e guardados em
	/// Resources/Raw/rotas_ribatejana.json. Para juntar mais rotas basta acrescentá-las ao ficheiro.
	/// </summary>
	public Task<IReadOnlyList<BusRoute>> GetRoutesAsync() => _routes ??= Task.Run(LoadRoutesAsync);

	static async Task<IReadOnlyList<MapStop>> LoadStopsAsync()
	{
		await using var stream = await FileSystem.OpenAppPackageFileAsync("paragens_samora_correia.json");
		var file = await JsonSerializer.DeserializeAsync(stream, BusDataJson.Default.StopsFile);
		return file?.Stops ?? [];
	}

	static async Task<IReadOnlyList<BusLine>> LoadTimetablesAsync()
	{
		await using var stream = await FileSystem.OpenAppPackageFileAsync("horarios_ribatejana.json");
		var file = await JsonSerializer.DeserializeAsync(stream, BusDataJson.Default.TimetableFile)
			?? throw new InvalidDataException("O ficheiro horarios_ribatejana.json está vazio.");

		return file.Lines.Select(line => new BusLine
		{
			Number = line.Number,
			Name = line.Name,
			Trips = line.Tables
				.SelectMany(table => table.Trips.Select(trip => ToTrip(line.Number, table, trip, file.Notes)))
				.OrderBy(trip => trip.LocalStop.Time)
				.ToList(),
		}).ToList();
	}

	static async Task<IReadOnlyList<BusRoute>> LoadRoutesAsync()
	{
		await using var stream = await FileSystem.OpenAppPackageFileAsync("rotas_ribatejana.json");
		var file = await JsonSerializer.DeserializeAsync(stream, BusDataJson.Default.RoutesFile)
			?? throw new InvalidDataException("O ficheiro rotas_ribatejana.json está vazio.");

		return file.Routes.Select(route => new BusRoute
		{
			Number = route.Number,
			Name = route.Name,
			Color = route.Color,
			Stops = route.Stops,
			Path = route.Path.Select(p => new GeoPoint(p[0], p[1])).ToList(),
		}).ToList();
	}

	/// <summary>Junta cada hora da tabela ao nome da paragem; as paragens sem hora são saltadas.</summary>
	static BusTrip ToTrip(string lineNumber, TableDto table, TripDto trip, Dictionary<string, string> notes)
	{
		if (trip.T.Count != table.Stops.Count)
			throw new InvalidDataException($"Linha {lineNumber}: um autocarro tem {trip.T.Count} horas para {table.Stops.Count} paragens.");

		var codes = trip.Note ?? "";
		var stops = new List<TripStop>();
		var previous = TimeSpan.Zero;
		for (var i = 0; i < table.Stops.Count; i++)
		{
			if (trip.T[i] is not { } text)
				continue;

			var time = TimeSpan.ParseExact(text, @"hh\:mm", null);
			if (time < previous)
				time += TimeSpan.FromDays(1); // passou a meia-noite
			previous = time;

			// Nota X: em Vila Franca de Xira este autocarro para, mas não na estação CP.
			var name = codes.Contains('X') && table.Stops[i] == "Vila Franca de Xira (Estação CP)"
				? "Vila Franca de Xira"
				: table.Stops[i];
			stops.Add(new TripStop { Name = name, Time = time });
		}

		return new BusTrip
		{
			LineNumber = lineNumber,
			Days = table.Days == "fds" ? ServiceDays.Weekends : ServiceDays.Weekdays,
			Note = DescribeNotes(codes, notes),
			// Letras das notas (as dos PDFs da Ribatejana, mais N e G para o horário de agosto):
			// A = só no período escolar, D = só fora dele, K = não a 13 de junho, L = não na Ascensão.
			OnlyIn = codes.Contains('A') ? SchoolPeriod.School
				: codes.Contains('D') ? SchoolPeriod.Holidays
				: null,
			SkipsAugust = codes.Contains('N'),
			OnlyInAugust = codes.Contains('G'),
			SkipsAscension = codes.Contains('L'),
			SkipsJune13 = codes.Contains('K'),
			Stops = stops,
		};
	}

	/// <summary>
	/// O texto das notas de um autocarro, ex.: "Só em período escolar · Não se faz na quinta-feira da Ascensão".
	/// As letras que não estão no dicionário (como a N, "não se faz em agosto") não aparecem no cartão.
	/// </summary>
	static string? DescribeNotes(string codes, Dictionary<string, string> notes)
	{
		var texts = codes
			.Select(code => notes.GetValueOrDefault(code.ToString()))
			.OfType<string>()
			.ToList();
		return texts.Count == 0 ? null : string.Join(" · ", texts);
	}

	// ===== Forma dos ficheiros JSON =====

	internal sealed class RoutesFile
	{
		public List<RouteDto> Routes { get; set; } = [];
	}

	internal sealed class RouteDto
	{
		public string Number { get; set; } = "";
		public string Name { get; set; } = "";
		public string Color { get; set; } = "#38BDF8";
		public List<RouteStop> Stops { get; set; } = [];

		/// <summary>Cada ponto é [latitude, longitude].</summary>
		public List<double[]> Path { get; set; } = [];
	}

	internal sealed class StopsFile
	{
		public List<MapStop> Stops { get; set; } = [];
	}

	internal sealed class TimetableFile
	{
		public Dictionary<string, string> Notes { get; set; } = [];
		public List<LineDto> Lines { get; set; } = [];
	}

	internal sealed class LineDto
	{
		public string Number { get; set; } = "";
		public string Name { get; set; } = "";
		public List<TableDto> Tables { get; set; } = [];
	}

	/// <summary>Uma tabela do PDF: as paragens por ordem e uma lista de autocarros (uma hora por paragem).</summary>
	internal sealed class TableDto
	{
		public string Days { get; set; } = "";
		public List<string> Stops { get; set; } = [];
		public List<TripDto> Trips { get; set; } = [];
	}

	internal sealed class TripDto
	{
		public List<string?> T { get; set; } = [];
		public string? Note { get; set; }
	}
}

/// <summary>
/// Leitor de JSON preparado quando a app é compilada ("source generation"). Sem isto, a primeira
/// leitura de cada ficheiro demorava segundos, porque o leitor descobria a forma dos dados ao correr.
/// </summary>
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(MockBusDataService.StopsFile))]
[JsonSerializable(typeof(MockBusDataService.TimetableFile))]
[JsonSerializable(typeof(MockBusDataService.RoutesFile))]
internal partial class BusDataJson : JsonSerializerContext;

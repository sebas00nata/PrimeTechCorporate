using System.Text.Json;
using System.Text.Json.Serialization;

namespace BussTrack.Models;

/// <summary>
/// Os horários que vêm do servidor: o JSON de dados_app() (Supabase), tal e qual. A app guarda-o
/// como cópia para funcionar sem rede, e passa-o para os mesmos modelos que os ecrãs já usam.
/// Forma: base-dados/migracoes/001_horarios.sql.
/// </summary>
public sealed class ServerTimetable
{
	readonly Dto _data;

	ServerTimetable(Dto data) => _data = data;

	/// <summary>Sobe sempre que os horários mudam no servidor.</summary>
	public int Version => _data.Versao;

	/// <summary>Lê o JSON; devolve null se estiver estragado ou incompleto (ex.: cópia cortada a meio).</summary>
	public static ServerTimetable? TryParse(string json)
	{
		try
		{
			var data = JsonSerializer.Deserialize(json, ServerJson.Default.Dto);
			return data?.Linhas is { Count: > 0 } ? new ServerTimetable(data) : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public IReadOnlyList<BusLine> ToLines()
	{
		var visible = _data.Notas
			.Where(n => n.Value.Mostrar)
			.ToDictionary(n => n.Key, n => n.Value.Texto);

		return _data.Linhas.Select(line => new BusLine
		{
			Number = line.Numero,
			Name = line.Nome,
			Trips = line.Viagens
				.Select(trip => TripNotes.CreateTrip(
					line.Numero,
					trip.Dias == "fds" ? ServiceDays.Weekends : ServiceDays.Weekdays,
					trip.Notas,
					trip.Horas.Select(h => new TripStop
					{
						Name = h[0].GetString() ?? "",
						Time = TimeSpan.FromMinutes(h[1].GetInt32()),
					}).ToList(),
					visible))
				.OrderBy(trip => trip.LocalStop.Time)
				.ToList(),
		}).ToList();
	}

	public IReadOnlyList<BusRoute> ToRoutes() => _data.Linhas.Select(line => new BusRoute
	{
		Number = line.Numero,
		Name = line.Nome,
		Color = line.Cor,
		Stops = line.Paragens.Select(p => new RouteStop { Name = p.Nome, Latitude = p.Lat, Longitude = p.Lon }).ToList(),
		Path = line.Tracado.Select(p => new GeoPoint(p[0], p[1])).ToList(),
	}).ToList();

	public IReadOnlyList<MapStop> ToStops() => _data.ParagensMapa.Select(p => new MapStop
	{
		OsmId = p.OsmId,
		Name = p.Nome,
		Street = p.Rua,
		Latitude = p.Lat,
		Longitude = p.Lon,
		HasShelter = p.Abrigo ?? false,
		HasBench = p.Banco ?? false,
	}).ToList();

	// ===== Forma do JSON (nomes iguais aos de dados_app) =====

	internal sealed class Dto
	{
		public int Versao { get; set; }
		public Dictionary<string, NoteDto> Notas { get; set; } = [];
		public List<LineDto> Linhas { get; set; } = [];
		[JsonPropertyName("paragens_mapa")] public List<MapStopDto> ParagensMapa { get; set; } = [];
	}

	internal sealed class NoteDto
	{
		public string Texto { get; set; } = "";
		public bool Mostrar { get; set; }
	}

	internal sealed class LineDto
	{
		public string Numero { get; set; } = "";
		public string Nome { get; set; } = "";
		public string Cor { get; set; } = "#38BDF8";
		/// <summary>Cada ponto é [latitude, longitude].</summary>
		public List<double[]> Tracado { get; set; } = [];
		public List<StopDto> Paragens { get; set; } = [];
		public List<TripDto> Viagens { get; set; } = [];
	}

	internal sealed class StopDto
	{
		public string Nome { get; set; } = "";
		public double Lat { get; set; }
		public double Lon { get; set; }
	}

	internal sealed class TripDto
	{
		public string Dias { get; set; } = "";
		public string Notas { get; set; } = "";
		/// <summary>Cada hora é [nome da paragem, minutos desde a meia-noite].</summary>
		public List<JsonElement[]> Horas { get; set; } = [];
	}

	internal sealed class MapStopDto
	{
		[JsonPropertyName("osm_id")] public long OsmId { get; set; }
		public string Nome { get; set; } = "";
		public string? Rua { get; set; }
		public double Lat { get; set; }
		public double Lon { get; set; }
		public bool? Abrigo { get; set; }
		public bool? Banco { get; set; }
	}
}

/// <summary>Leitor do JSON do servidor preparado ao compilar (mais rápido do que descobrir a forma ao correr).</summary>
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(ServerTimetable.Dto))]
internal partial class ServerJson : JsonSerializerContext;

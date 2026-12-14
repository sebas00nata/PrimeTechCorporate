using System.Diagnostics;
using BussTrack.Models;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace BussTrack.Services;

/// <summary>
/// Horários, percursos e paragens vindos do servidor (Supabase), com uma cópia no telemóvel.
/// A app nunca espera pela rede: usa a cópia guardada (ou, na primeira vez, os JSON que traz)
/// e, em segundo plano, vê se há horários novos. Os novos ficam para a próxima vez que a app abrir.
/// </summary>
public sealed class SupabaseBusDataService(SupabaseConnection connection, MockBusDataService bundled) : IBusDataService
{
	const string CacheFileName = "horarios_servidor.json";

	static string CachePath => Path.Combine(FileSystem.AppDataDirectory, CacheFileName);

	Task<ServerTimetable?>? _cache;
	Task<IReadOnlyList<BusLine>>? _lines;
	Task<IReadOnlyList<BusRoute>>? _routes;
	Task<IReadOnlyList<MapStop>>? _stops;
	int _refreshStarted;

	// Exemplos do protótipo: não são dados do servidor.
	public Task<IReadOnlyList<FavoriteTrip>> GetFavoritesAsync() => bundled.GetFavoritesAsync();
	public Task<IReadOnlyList<NearbyStop>> GetNearbyStopsAsync() => bundled.GetNearbyStopsAsync();

	public Task<IReadOnlyList<BusLine>> GetTimetablesAsync() =>
		_lines ??= LoadAsync(data => data.ToLines(), bundled.GetTimetablesAsync);

	public Task<IReadOnlyList<BusRoute>> GetRoutesAsync() =>
		_routes ??= LoadAsync(data => data.ToRoutes(), bundled.GetRoutesAsync);

	public Task<IReadOnlyList<MapStop>> GetStopsAsync() =>
		_stops ??= LoadAsync(data => data.ToStops(), bundled.GetStopsAsync);

	async Task<IReadOnlyList<T>> LoadAsync<T>(
		Func<ServerTimetable, IReadOnlyList<T>> fromServer,
		Func<Task<IReadOnlyList<T>>> fromBundle)
	{
		var cache = await (_cache ??= Task.Run(ReadCache));
		StartRefresh(cache?.Version);
		return cache is null ? await fromBundle() : await Task.Run(() => fromServer(cache));
	}

	/// <summary>A cópia guardada, ou null se não houver ou estiver estragada.</summary>
	static ServerTimetable? ReadCache()
	{
		try
		{
			return File.Exists(CachePath) ? ServerTimetable.TryParse(File.ReadAllText(CachePath)) : null;
		}
		catch (IOException e)
		{
			Debug.WriteLine($"[Horários] Cópia ilegível: {e.Message}");
			return null;
		}
	}

	/// <summary>Uma vez por arranque: se a versão do servidor for outra, descarrega e guarda.</summary>
	void StartRefresh(int? localVersion)
	{
		if (Interlocked.Exchange(ref _refreshStarted, 1) == 0)
			_ = Task.Run(() => RefreshAsync(localVersion));
	}

	async Task RefreshAsync(int? localVersion)
	{
		try
		{
			await connection.ReadyAsync();
			var client = connection.Client;

			var version = await client.From<TimetableVersion>().Select("versao").Single();
			if (version is null || version.Version == localVersion)
				return;

			var response = await client.Rpc("dados_app", new Dictionary<string, object>());
			var json = response.Content;
			if (json is null || ServerTimetable.TryParse(json) is null)
				return;

			// Escreve ao lado e troca de uma vez: uma cópia cortada a meio nunca fica no lugar da boa.
			var temp = CachePath + ".tmp";
			await File.WriteAllTextAsync(temp, json);
			File.Move(temp, CachePath, overwrite: true);
			Debug.WriteLine($"[Horários] Versão {version.Version} guardada (antes: {localVersion?.ToString() ?? "nenhuma"}).");
		}
		catch (Exception e)
		{
			// Sem rede ou servidor pausado: fica a cópia que havia.
			Debug.WriteLine($"[Horários] Não foi possível atualizar: {e.Message}");
		}
	}

	/// <summary>A tabela versao_horarios (uma só linha).</summary>
	[Table("versao_horarios")]
	public sealed class TimetableVersion : BaseModel
	{
		[Column("versao")]
		public int Version { get; set; }
	}
}

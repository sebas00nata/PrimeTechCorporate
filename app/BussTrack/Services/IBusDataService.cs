using BussTrack.Models;

namespace BussTrack.Services;

/// <summary>
/// De onde vêm os dados dos autocarros. Por agora são dados de exemplo
/// (<see cref="MockBusDataService"/>); mais tarde será o servidor (API).
/// </summary>
public interface IBusDataService
{
	Task<IReadOnlyList<FavoriteTrip>> GetFavoritesAsync();
	Task<IReadOnlyList<NearbyStop>> GetNearbyStopsAsync();

	/// <summary>Todas as paragens da Ribatejana em Samora Correia.</summary>
	Task<IReadOnlyList<MapStop>> GetStopsAsync();

	/// <summary>Horários das linhas da Ribatejana que passam em Samora Correia.</summary>
	Task<IReadOnlyList<BusLine>> GetTimetablesAsync();

	/// <summary>Percursos das linhas da Ribatejana que passam em Samora Correia, para desenhar no mapa.</summary>
	Task<IReadOnlyList<BusRoute>> GetRoutesAsync();
}

using BussTrack.Services;

namespace BussTrack.ViewModels;

/// <summary>Dados do ecrã Início que vêm por ligação (binding). Os cartões são feitos no HomePage.xaml.cs.</summary>
public class HomeViewModel
{
	readonly IBusDataService _data;
	bool _preloaded;

	public HomeViewModel(IBusDataService data)
	{
		_data = data;
	}

	public string Greeting => DateTime.Now.Hour switch
	{
		< 6 => "Boa noite!",
		< 12 => "Bom dia!",
		< 20 => "Boa tarde!",
		_ => "Boa noite!",
	};

	/// <summary>
	/// Começa já a ler (em segundo plano) os dados do Mapa e dos Horários,
	/// para esses separadores abrirem logo quando se tocar neles.
	/// </summary>
	public void Preload()
	{
		if (_preloaded)
			return;
		_preloaded = true;
		_ = _data.GetStopsAsync();
		_ = _data.GetRoutesAsync();
		_ = _data.GetTimetablesAsync();
	}
}

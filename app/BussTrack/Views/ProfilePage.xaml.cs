using BussTrack.Services;

namespace BussTrack.Views;

/// <summary>Perfil: preenche os números (linhas, paragens, favoritas), o estado da acessibilidade e a versão.</summary>
public partial class ProfilePage : ContentPage
{
	public ProfilePage()
	{
		InitializeComponent();
		VersionLabel.Text = $"BussTrack {AppInfo.Current.VersionString}";
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		Motion.Refresh();

		MotionState.Text = Motion.IsReduced ? "Desligadas" : "Ligadas";
		MotionState.TextColor = Theme.Get<Color>(Motion.IsReduced ? "BtTextLight" : "BtSuccess");
		FontScaleState.Text = $"{ReadFontScale() * 100:0}%";

		if (IPlatformApplication.Current?.Services.GetService<IBusDataService>() is not { } data)
			return;

		var lines = await data.GetTimetablesAsync();
		var stops = await data.GetStopsAsync();
		var trips = lines.Sum(l => l.Trips.Count);
		ZoneDetails.Text = $"{lines.Count} linhas da Ribatejana passam cá · {stops.Count} paragens no mapa";
		TimetableSource.Text = $"PDFs dos horários da Ribatejana (ribatejana.pt): {lines.Count} linhas e {trips} viagens.";

		var favorites = lines.Where(l => FavoriteLines.Contains(l.Number)).Select(l => l.Number).ToList();
		FavoritesTitle.Text = favorites.Count switch
		{
			0 => "Sem linhas favoritas",
			1 => "1 linha favorita",
			_ => $"{favorites.Count} linhas favoritas",
		};
		FavoritesDetails.Text = favorites.Count == 0
			? "No Mapa, abre o painel Linhas e toca na estrela de uma linha. Aparecem no Início com o próximo autocarro."
			: $"{string.Join(", ", favorites)}. Aparecem no Início com o próximo autocarro.";
	}

	void OnOpenMapTapped(object? sender, TappedEventArgs e) => _ = Shell.Current.GoToAsync("//mapa", false);

	static float ReadFontScale()
	{
#if ANDROID
		return Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1f;
#else
		return 1f;
#endif
	}
}

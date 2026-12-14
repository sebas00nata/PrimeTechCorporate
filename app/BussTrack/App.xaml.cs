using Microsoft.Extensions.DependencyInjection;

namespace BussTrack;

public partial class App : Application
{
	// FavoritesSync só precisa de existir: escuta a conta e as favoritas a partir do construtor.
	public App(Services.AccountService account, Services.FavoritesSync favoritesSync)
	{
		InitializeComponent();

		// O BussTrack usa sempre o tema escuro, seja qual for o tema do telemóvel.
		UserAppTheme = AppTheme.Dark;

		// Prepara o mapa em segundo plano para o separador "Mapa" abrir mais depressa.
		Services.MapWarmUp.Start();

		// A conta arranca fora do ecrã: lê a sessão guardada e o perfil (sem rede, a app segue sem conta).
		_ = account.InitializeAsync();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}
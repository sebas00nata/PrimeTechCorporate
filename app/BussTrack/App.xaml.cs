using Microsoft.Extensions.DependencyInjection;

namespace BussTrack;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();

		// O BussTrack usa sempre o tema escuro, seja qual for o tema do telemóvel.
		UserAppTheme = AppTheme.Dark;

		// Prepara o mapa em segundo plano para o separador "Mapa" abrir mais depressa.
		Services.MapWarmUp.Start();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}
using Microsoft.Extensions.DependencyInjection;

namespace BussTrack;

public partial class App : Application
{
	// FavoritesSync só precisa de existir: escuta a conta e as favoritas a partir do construtor.
	readonly Models.WelcomeGate _welcome;
	readonly IServiceProvider _services;

	public App(Services.AccountService account, Services.FavoritesSync favoritesSync,
		Models.WelcomeGate welcome, IServiceProvider services)
	{
		_welcome = welcome;
		_services = services;

		InitializeComponent();

		// O BussTrack usa sempre o tema escuro, seja qual for o tema do telemóvel.
		UserAppTheme = AppTheme.Dark;
		Views.Theme.ApplyDayTint();

		// Prepara o mapa em segundo plano para o separador "Mapa" abrir mais depressa.
		Services.MapWarmUp.Start();

		// A conta arranca fora do ecrã: lê a sessão guardada e o perfil (sem rede, a app segue sem conta).
		_ = account.InitializeAsync();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// Primeira abertura ou depois de sair da conta: começa nas boas-vindas, que trocam a página
		// da janela para o AppShell quando a pessoa escolhe. Assim o Início não pisca por trás.
		Page first = _welcome.ShouldShow ? _services.GetRequiredService<Views.WelcomePage>() : new AppShell();
		var window = new Window(first);
		// Ao voltar à app, o fundo acerta-se pela hora (o Início também o faz, minuto a minuto).
		window.Resumed += (_, _) => Views.Theme.ApplyDayTint();
		return window;
	}
}
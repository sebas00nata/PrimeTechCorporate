using BussTrack.Services;

namespace BussTrack.Views;

/// <summary>Perfil: preenche os números (linhas, paragens, favoritas), o estado da acessibilidade e a versão.</summary>
public partial class ProfilePage : TabView
{
	public override string Route => "perfil";
	public override string TabTitle => "Perfil";

	public ProfilePage()
	{
		InitializeComponent();
		VersionLabel.Text = $"BussTrack {AppInfo.Current.VersionString}";
		if (Account is { } account)
			account.Changed += () => Dispatcher.Dispatch(UpdateAccount);
		UpdateAccount();
	}

	static AccountService? Account => IPlatformApplication.Current?.Services.GetService<AccountService>();

	/// <summary>A página que está no ecrã (para abrir o Entrar por cima e para as perguntas).</summary>
	Page? HostPage => Window?.Page ?? Application.Current?.Windows.FirstOrDefault()?.Page;

	void UpdateAccount()
	{
		var account = Account;
		var signedIn = account?.IsSignedIn == true;
		SignedOutButtons.IsVisible = !signedIn;
		SignedInButtons.IsVisible = signedIn;
		if (!signedIn)
		{
			AccountTitle.Text = "Sem sessão iniciada";
			AccountDetails.Text = "Entra para guardar as tuas linhas favoritas na conta (a mesma do site).";
			return;
		}
		var profile = account!.Profile;
		AccountTitle.Text = profile is null ? "Sessão iniciada" : $"Olá, {profile.FirstName}";
		AccountDetails.Text = profile is null
			? "As tuas linhas favoritas ficam guardadas na conta."
			: $"{profile.PlanText}. As tuas linhas favoritas ficam guardadas na conta.";
	}

	async void OnSignInTapped(object? sender, TappedEventArgs e) => await OpenAccountPageAsync(signUp: false);
	async void OnSignUpTapped(object? sender, TappedEventArgs e) => await OpenAccountPageAsync(signUp: true);

	async Task OpenAccountPageAsync(bool signUp)
	{
		if (Account is { } account && HostPage is { } page)
			await page.Navigation.PushModalAsync(new AccountPage(account, signUp));
	}

	async void OnSignOutTapped(object? sender, TappedEventArgs e)
	{
		if (Account is not { } account || HostPage is not { } page)
			return;
		if (await page.DisplayAlertAsync("Terminar sessão?",
				"As linhas favoritas ficam neste telemóvel. A sessão do site não muda.", "Sair", "Cancelar"))
			await account.SignOutAsync();
	}

	async void OnDeleteAccountTapped(object? sender, TappedEventArgs e)
	{
		if (Account is not { } account || HostPage is not { } page)
			return;
		if (!await page.DisplayAlertAsync("Apagar a conta?",
				"A conta e as linhas favoritas guardadas nela são apagadas para sempre, aqui e no site. Não dá para desfazer.",
				"Apagar", "Cancelar"))
			return;
		if (await account.DeleteAccountAsync() is { } error)
			await page.DisplayAlertAsync("Não foi possível apagar", error, "OK");
	}

	/// <summary>Preenche os textos já antes da primeira visita (a troca fica sem nada para mudar).</summary>
	protected override Task PrepareAsync() => UpdateTextsAsync();

	public override void OnTabAppearing()
	{
		_ = EnsurePreparedAsync();
		// Primeiro a imagem da troca, depois o conteúdo novo (na imagem seguinte).
		// Pôr num Label o texto que já lá está não faz nada, por isso normalmente nada muda.
		Dispatcher.Dispatch(async () =>
		{
			if (IsShown)
				await UpdateTextsAsync();
		});
	}

	async Task UpdateTextsAsync()
	{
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

	void OnOpenMapTapped(object? sender, TappedEventArgs e) => TabHostPage.Go("mapa");

	static float ReadFontScale()
	{
#if ANDROID
		return Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1f;
#else
		return 1f;
#endif
	}
}

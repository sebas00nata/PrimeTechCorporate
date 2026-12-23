using BussTrack.Models;
using BussTrack.Services;

namespace BussTrack.Views;

/// <summary>Perfil: a conta, os números, a lista das favoritas, o estado da acessibilidade e a versão.</summary>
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
		// (Escondido não se mexe em nada: a lista atualiza-se ao aparecer.)
		FavoriteLines.Replaced += () => Dispatcher.Dispatch(async () =>
		{
			if (IsShown)
				await UpdateTextsAsync();
		});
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
		AccountActions.IsVisible = signedIn;
		var profile = signedIn ? account!.Profile : null;

		// Sem nome (ou sem sessão) fica o boneco em vez da inicial.
		AccountInitial.Text = Initials.Of(profile?.Name);
		AccountInitial.IsVisible = AccountInitial.Text is not null;
		AccountIcon.IsVisible = !AccountInitial.IsVisible;

		// O plano: amarelo só no Premium.
		var premium = profile?.Plan == "premium";
		PlanBadge.IsVisible = profile is not null;
		PlanText.Text = profile?.PlanText;
		PlanText.TextColor = Theme.Get<Color>(premium ? "BtOnAccent" : "BtTextLight");
		PlanBadge.BackgroundColor = premium ? Theme.Get<Color>("BtWarning") : Colors.Transparent;
		PlanBadge.Stroke = Theme.Get<Color>(premium ? "BtWarning" : "BtTextSoft");

		if (!signedIn)
		{
			AccountTitle.Text = "Sem sessão iniciada";
			AccountDetails.Text = "Entra para guardar as tuas linhas favoritas na conta (a mesma do site).";
			return;
		}
		AccountTitle.Text = string.IsNullOrWhiteSpace(profile?.Name) ? "Sessão iniciada" : profile.Name;
		AccountDetails.Text = "As tuas linhas favoritas ficam guardadas na conta.";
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

	// Os cartões que cabem no ecrã (conta, linhas, acessibilidade).
	protected override IEnumerable<VisualElement> EntranceViews => Sections.Children.OfType<Border>().Take(3);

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
		TimetableSource.Text = $"PDFs dos horários da Ribatejana (ribatejana.pt): {lines.Count} linhas e {trips} viagens.";
		LinesCount.Text = lines.Count.ToString();
		StopsCount.Text = stops.Count.ToString();
		// Cada número lê-se junto com o nome dele (TalkBack).
		SemanticProperties.SetDescription(LinesStat, $"{LinesCount.Text} linhas");
		SemanticProperties.SetDescription(StopsStat, $"{StopsCount.Text} paragens");
		ShowFavorites(lines, await data.GetRoutesAsync());
	}

	// ===== Linhas favoritas =====

	/// <summary>A versão das favoritas que está no ecrã: se nada mudou, a lista não se refaz.</summary>
	int _shownFavoritesVersion = -1;

	void ShowFavorites(IReadOnlyList<BusLine> lines, IReadOnlyList<BusRoute> routes)
	{
		if (_shownFavoritesVersion == FavoriteLines.Version)
			return;
		_shownFavoritesVersion = FavoriteLines.Version;

		FavoritesList.Children.Clear();
		foreach (var line in lines.Where(l => FavoriteLines.Contains(l.Number)))
			FavoritesList.Children.Add(CreateFavoriteRow(line, routes.FirstOrDefault(r => r.Number == line.Number)));
		ShowFavoritesCount();
	}

	void ShowFavoritesCount()
	{
		FavoritesCount.Text = FavoritesList.Children.OfType<View>().Count(row => FavoriteLines.Contains(row.AutomationId)).ToString();
		SemanticProperties.SetDescription(FavoritesStat, $"{FavoritesCount.Text} favoritas");
		FavoritesEmpty.IsVisible = FavoritesList.Children.Count == 0;
	}

	/// <summary>
	/// Uma favorita: o número na cor da linha, o percurso e a estrela. Tirar a estrela não faz a linha
	/// desaparecer logo (só ao voltar ao Perfil): se foi sem querer, basta tocar outra vez.
	/// </summary>
	Grid CreateFavoriteRow(BusLine line, BusRoute? route)
	{
		var badge = new Border
		{
			Style = Theme.Get<Style>("BtLineBadge"),
			BackgroundColor = route is null ? Theme.Get<Color>("BtAccent") : Color.FromArgb(route.Color),
			MinimumWidthRequest = 58,
			Content = new Label { Text = line.Number, Style = Theme.Get<Style>("BtLineBadgeText") },
		};
		var name = new Label
		{
			Text = line.Name,
			Style = Theme.Get<Style>("BtCardTitle"),
			FontSize = 15,
			LineBreakMode = LineBreakMode.WordWrap,
			VerticalOptions = LayoutOptions.Center,
		};

		var star = new Image { Source = "ic_star.png", WidthRequest = 26, HeightRequest = 26, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		var starTarget = new Grid { WidthRequest = 48, HeightRequest = 48, Children = { star } }; // 48: o mínimo para o dedo
		SemanticProperties.SetDescription(starTarget, $"Tirar a linha {line.Number} das favoritas");
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) =>
		{
			var favorite = FavoriteLines.Toggle(line.Number);
			_shownFavoritesVersion = FavoriteLines.Version; // a lista fica como está até se voltar ao Perfil
			_favoritesToRebuild = true;
			star.Source = favorite ? "ic_star.png" : "ic_star_outline.png";
			SemanticProperties.SetDescription(starTarget, favorite
				? $"Tirar a linha {line.Number} das favoritas"
				: $"Guardar a linha {line.Number} nas favoritas");
			SemanticScreenReader.Announce(favorite ? $"Linha {line.Number} nas favoritas" : $"Linha {line.Number} tirada das favoritas");
			ShowFavoritesCount();
		};
		starTarget.GestureRecognizers.Add(tap);
		PressFeedback.SetIsEnabled(starTarget, true);

		var row = new Grid
		{
			AutomationId = line.Number,
			ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
			ColumnSpacing = 14,
			MinimumHeightRequest = 56,
		};
		row.Add(badge, 0);
		row.Add(name, 1);
		row.Add(starTarget, 2);
		return row;
	}

	bool _favoritesToRebuild;

	/// <summary>Já fora do ecrã: da próxima vez a lista vem sem as que se tiraram.</summary>
	public override void OnTabDisappearing()
	{
		if (!_favoritesToRebuild)
			return;
		_favoritesToRebuild = false;
		_shownFavoritesVersion = -1;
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

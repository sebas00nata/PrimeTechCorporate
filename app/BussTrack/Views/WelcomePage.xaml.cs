using BussTrack.Models;
using BussTrack.Services;

namespace BussTrack.Views;

/// <summary>
/// Boas-vindas no arranque. Segue para a app (troca a página da janela para o AppShell) quando
/// a pessoa continua sem conta ou quando aparece uma sessão: a que já estava guardada, uma entrada
/// ou criação de conta na AccountPage, ou o link busstrack://entrar do site.
/// </summary>
public partial class WelcomePage : ContentPage
{
	/// <summary>A altura a partir da qual a linha cabe entre os textos e os botões. A letra grande do telemóvel pede mais.</summary>
	static double MinHeightForRoad => 640 + 400 * Math.Max(0, FontScale - 1);

	static double FontScale =>
#if ANDROID
		Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1;
#else
		1;
#endif

	readonly AccountService _account;
	readonly WelcomeGate _gate;
	bool _done;
	bool _opening;
	bool _shown;
	bool _subscribed;

	public WelcomePage(AccountService account, WelcomeGate gate)
	{
		_account = account;
		_gate = gate;
		InitializeComponent();
		// Em ecrãs baixos, ou com letra grande, o espaço é para os textos e os botões.
		SizeChanged += (_, _) => Road.IsVisible = Height >= MinHeightForRoad;
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		// Volta a aparecer sempre que a AccountPage fecha: subscrever só uma vez, senão a conta
		// (que vive a app toda) ficava agarrada a esta página.
		if (!_subscribed && !_done)
		{
			_subscribed = true;
			_account.Changed += OnAccountChanged;
		}
		// A sessão guardada pode já estar lida (a conta arranca no construtor do App).
		OnAccountChanged();

		if (!_shown)
		{
			_shown = true;
			_ = AnimateInAsync();
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		// A AccountPage por cima também faz desaparecer esta página: só se larga a conta ao sair de vez.
		if (_done)
			Unsubscribe();
	}

	void Unsubscribe()
	{
		if (!_subscribed)
			return;
		_subscribed = false;
		_account.Changed -= OnAccountChanged;
	}

	void OnAccountChanged()
	{
		if (_account.IsSignedIn)
			MainThread.BeginInvokeOnMainThread(() =>
			{
				// Com a AccountPage aberta, é ela que se fecha depois de entrar (PopModalAsync).
				// Trocar a janela antes deixava-a sem nada para fechar e a app ia abaixo.
				// Quando se fechar, o OnAppearing desta página volta a passar por aqui.
				if (Navigation.ModalStack.Count == 0)
					GoToApp();
			});
	}

	async void OnSignInTapped(object? sender, TappedEventArgs e) => await OpenAccountAsync(signUp: false);
	async void OnSignUpTapped(object? sender, TappedEventArgs e) => await OpenAccountAsync(signUp: true);
	void OnGuestTapped(object? sender, TappedEventArgs e)
	{
		// Com a AccountPage a abrir (ou aberta), trocar a janela deixava-a a meio: ignora-se o toque.
		if (_opening || Navigation.ModalStack.Count > 0)
			return;
		GoToApp();
	}

	async Task OpenAccountAsync(bool signUp)
	{
		// Dois toques rápidos não abrem duas páginas de conta.
		if (_done || _opening || Navigation.ModalStack.Count > 0)
			return;
		_opening = true;
		try
		{
			await Navigation.PushModalAsync(new AccountPage(_account, signUp));
		}
		finally
		{
			_opening = false;
		}
	}

	/// <summary>Segue para a app uma só vez, mesmo com toques repetidos ou avisos da conta seguidos.</summary>
	void GoToApp()
	{
		if (_done || Window is not { } window)
			return;
		_done = true;
		Unsubscribe();
		_gate.MarkSeen();
		window.Page = new AppShell();
	}

	async Task AnimateInAsync()
	{
		if (Motion.IsReduced)
			return;
		Road.Play();
		Root.Opacity = 0;
		Root.TranslationY = 12;
		await Task.WhenAll(
			Root.FadeToAsync(1, 250, Easing.CubicOut),
			Root.TranslateToAsync(0, 0, 250, Easing.CubicOut));
	}
}

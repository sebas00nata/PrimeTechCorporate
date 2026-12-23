using System.Text.RegularExpressions;
using BussTrack.Services;

namespace BussTrack.Views;

/// <summary>Entrar ou criar conta. Abre por cima do Perfil e fecha-se quando corre bem.</summary>
public partial class AccountPage : ContentPage
{
	const int MinPassword = 8;

	readonly AccountService _account;
	bool _signUp;
	bool _premium;
	bool _busy;

	public AccountPage(AccountService account, bool signUp)
	{
		_account = account;
		InitializeComponent();
		SetMode(signUp);
		SetPlan(false);
	}

	void SetMode(bool signUp)
	{
		_signUp = signUp;
		TitleLabel.Text = signUp ? "Criar conta" : "Entrar";
		SubmitText.Text = signUp ? "Criar conta" : "Entrar";
		SemanticProperties.SetDescription(SubmitButton, SubmitText.Text);
		NameField.IsVisible = signUp;
		PlanField.IsVisible = signUp;
		PasswordHelp.IsVisible = signUp;
		Highlight(SignInTab, SignInTabText, !signUp);
		Highlight(SignUpTab, SignUpTabText, signUp);
		ShowError(null);
	}

	void SetPlan(bool premium)
	{
		_premium = premium;
		Highlight(FreePlan, FreePlanText, !premium);
		Highlight(PremiumPlan, PremiumPlanText, premium);
	}

	static void Highlight(Border box, Label text, bool on)
	{
		box.BackgroundColor = Theme.Get<Color>(on ? "BtSurfaceFav" : "BtSurface");
		box.Stroke = Theme.Get<Color>(on ? "BtAccent" : "BtCardBorder");
		text.TextColor = Theme.Get<Color>(on ? "BtAccent" : "BtTextLight");
	}

	/// <summary>O campo onde se está a escrever fica com o contorno azul.</summary>
	void OnFieldFocused(object? sender, FocusEventArgs e) => SetFieldStroke(sender, "BtAccent");
	void OnFieldUnfocused(object? sender, FocusEventArgs e) => SetFieldStroke(sender, "BtTextSoft");

	static void SetFieldStroke(object? entry, string color)
	{
		// O Border do campo: o pai do Entry, ou o avô (a palavra-passe divide o campo com o "Mostrar").
		var parent = (entry as Element)?.Parent;
		if ((parent as Border ?? parent?.Parent as Border) is { } field)
			field.Stroke = Theme.Get<Color>(color);
	}

	void OnShowPasswordTapped(object? sender, TappedEventArgs e)
	{
		PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
		ShowPasswordText.Text = PasswordEntry.IsPassword ? "Mostrar" : "Esconder";
		SemanticProperties.SetDescription(ShowPasswordButton, PasswordEntry.IsPassword ? "Mostrar a palavra-passe" : "Esconder a palavra-passe");
		PasswordEntry.CursorPosition = PasswordEntry.Text?.Length ?? 0; // o Android punha o cursor no início
	}

	void OnSignInTabTapped(object? sender, TappedEventArgs e) => SetMode(false);
	void OnSignUpTabTapped(object? sender, TappedEventArgs e) => SetMode(true);
	void OnFreePlanTapped(object? sender, TappedEventArgs e) => SetPlan(false);
	void OnPremiumPlanTapped(object? sender, TappedEventArgs e) => SetPlan(true);

	async void OnCloseTapped(object? sender, TappedEventArgs e) => await Navigation.PopModalAsync();

	async void OnSubmitTapped(object? sender, EventArgs e)
	{
		if (_busy || Validate() is not null)
			return;

		SetBusy(true);
		var email = EmailEntry.Text ?? "";
		var password = PasswordEntry.Text ?? "";
		var error = _signUp
			? await _account.SignUpAsync(NameEntry.Text ?? "", email, password, _premium)
			: await _account.SignInAsync(email, password);
		SetBusy(false);

		if (error is null)
			await Navigation.PopModalAsync();
		else
			ShowError(error);
	}

	/// <summary>As mesmas regras do site (js/conta.js). Mostra e devolve o primeiro erro.</summary>
	string? Validate()
	{
		var email = (EmailEntry.Text ?? "").Trim();
		var password = PasswordEntry.Text ?? "";
		var error =
			_signUp && string.IsNullOrWhiteSpace(NameEntry.Text) ? "Escreve o teu nome."
			: email.Length == 0 ? "Escreve o teu email."
			: !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$") ? "Este email não parece certo. Exemplo: nome@email.com"
			: password.Length == 0 ? "Escreve a palavra-passe."
			: _signUp && password.Length < MinPassword ? "A palavra-passe precisa de pelo menos 8 caracteres."
			: null;
		ShowError(error);
		return error;
	}

	void ShowError(string? message)
	{
		StatusLabel.Text = message ?? "";
		StatusLabel.IsVisible = message is not null;
		if (message is not null)
			SemanticScreenReader.Announce(message);
	}

	void SetBusy(bool busy)
	{
		_busy = busy;
		Busy.IsRunning = Busy.IsVisible = busy;
		SubmitButton.Opacity = busy ? 0.7 : 1;
	}
}

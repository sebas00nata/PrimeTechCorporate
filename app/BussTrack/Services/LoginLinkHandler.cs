using BussTrack.Models;

namespace BussTrack.Services;

/// <summary>
/// Quando o site abre a app com busstrack://entrar?codigo=…: troca o código por uma sessão nova
/// (só desta app) e diz à pessoa se correu bem.
/// </summary>
public static class LoginLinkHandler
{
	public static async Task HandleAsync(Uri uri)
	{
		if (AppLink.TryGetLoginCode(uri) is not { } code
			|| IPlatformApplication.Current?.Services.GetService<AccountService>() is not { } account)
			return;

		var error = await account.SignInWithCodeAsync(code);

		// Com a app fechada, o link chega antes de haver ecrã: espera um pouco por ele.
		for (var i = 0; i < 50 && CurrentPage() is null; i++)
			await Task.Delay(100);

		await MainThread.InvokeOnMainThreadAsync(async () =>
		{
			if (CurrentPage() is not { } page)
				return;
			if (error is null)
				await page.DisplayAlertAsync("Sessão iniciada", AccountMessages.SignedInFromSite, "OK");
			else
				await page.DisplayAlertAsync("Não foi possível entrar", error, "OK");
		});
	}

	static Page? CurrentPage() => Application.Current?.Windows.FirstOrDefault()?.Page;
}

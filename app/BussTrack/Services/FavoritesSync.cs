using System.Diagnostics;
using System.Text.Json;
using BussTrack.Models;

namespace BussTrack.Services;

/// <summary>
/// Com sessão iniciada, as linhas favoritas do telemóvel (<see cref="FavoriteLines"/>) são um espelho
/// das da conta:
/// - ao entrar, juntam-se as do telemóvel às da conta (ninguém perde as que tinha);
/// - ao abrir a app já com sessão, manda a conta (pode ter mudado no site), a não ser que haja
///   mudanças deste telemóvel por enviar;
/// - cada mudança envia a lista toda (1 s depois do último toque);
/// - sem rede, fica marcado para enviar quando a rede voltar ou a app abrir outra vez;
/// - ao sair, o telemóvel fica com a lista que tinha.
/// </summary>
public sealed class FavoritesSync
{
	const string PendingKey = "favoritasPorEnviar";

	readonly SupabaseConnection _connection;
	readonly AccountService _account;
	CancellationTokenSource? _debounce;
	bool _wasSignedIn;
	bool _started;

	public FavoritesSync(SupabaseConnection connection, AccountService account)
	{
		_connection = connection;
		_account = account;
		_account.Changed += OnAccountChanged;
		FavoriteLines.Changed += OnFavoritesChanged;
		Connectivity.Current.ConnectivityChanged += (_, e) =>
		{
			if (e.NetworkAccess == NetworkAccess.Internet && Preferences.Default.Get(PendingKey, false))
				_ = SendAsync();
		};
	}

	void OnAccountChanged()
	{
		var signedIn = _account.IsSignedIn;
		var firstTime = !_started;
		_started = true;
		if (firstTime && signedIn)
			_ = Preferences.Default.Get(PendingKey, false) ? SendAsync() : PullAsync();
		else if (signedIn && !_wasSignedIn)
			_ = MergeOnSignInAsync();
		else if (signedIn && Preferences.Default.Get(PendingKey, false))
			_ = SendAsync();
		_wasSignedIn = signedIn;
	}

	async Task MergeOnSignInAsync()
	{
		try
		{
			var response = await _connection.Client.Rpc("guardar_favoritas", new Dictionary<string, object>
			{
				// Primeiro lê-se a conta: enviar a lista do telemóvel junta-a à da conta no passo seguinte.
				["numeros"] = await ReadAccountFavoritesAsync() is { } account
					? FavoritesMerge.Union(FavoriteLines.All, account)
					: FavoriteLines.All,
			});
			if (ParseList(response.Content) is { } saved)
				MainThread.BeginInvokeOnMainThread(() => FavoriteLines.ReplaceAll(saved));
			Preferences.Default.Set(PendingKey, false);
		}
		catch (Exception e)
		{
			Debug.WriteLine($"[Favoritas] Juntar falhou: {e.Message}");
			Preferences.Default.Set(PendingKey, true);
		}
	}

	/// <summary>O telemóvel fica com as favoritas da conta.</summary>
	async Task PullAsync()
	{
		try
		{
			if (await ReadAccountFavoritesAsync() is { } account)
				MainThread.BeginInvokeOnMainThread(() => FavoriteLines.ReplaceAll(account));
		}
		catch (Exception e)
		{
			Debug.WriteLine($"[Favoritas] Ler a conta falhou: {e.Message}");
		}
	}

	async Task<IReadOnlyList<string>?> ReadAccountFavoritesAsync()
	{
		var response = await _connection.Client.Rpc("as_minhas_favoritas", new Dictionary<string, object>());
		return ParseList(response.Content);
	}

	void OnFavoritesChanged()
	{
		if (!_account.IsSignedIn)
			return;

		_debounce?.Cancel();
		var cts = _debounce = new CancellationTokenSource();
		_ = Task.Delay(TimeSpan.FromSeconds(1), cts.Token).ContinueWith(
			t => { if (!t.IsCanceled) _ = SendAsync(); },
			TaskScheduler.Default);
	}

	/// <summary>Envia a lista toda do telemóvel para a conta.</summary>
	async Task SendAsync()
	{
		if (!_account.IsSignedIn)
			return;
		try
		{
			await _connection.Client.Rpc("guardar_favoritas", new Dictionary<string, object> { ["numeros"] = FavoriteLines.All });
			Preferences.Default.Set(PendingKey, false);
		}
		catch (Exception e)
		{
			Debug.WriteLine($"[Favoritas] Envio adiado: {e.Message}");
			Preferences.Default.Set(PendingKey, true);
		}
	}

	/// <summary>Uma lista JSON de textos (["901","903"]), ou null.</summary>
	static IReadOnlyList<string>? ParseList(string? json)
	{
		if (string.IsNullOrEmpty(json))
			return null;
		try
		{
			using var doc = JsonDocument.Parse(json);
			return doc.RootElement.ValueKind == JsonValueKind.Array
				? doc.RootElement.EnumerateArray().Select(e => e.GetString()).OfType<string>().ToList()
				: null;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}

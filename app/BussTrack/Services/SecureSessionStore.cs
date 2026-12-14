using System.Diagnostics;
using System.Text.Json;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace BussTrack.Services;

/// <summary>
/// Guarda a sessão da conta no armazenamento seguro do telemóvel (no Android, cifrado com o Keystore),
/// para a pessoa não ter de entrar outra vez sempre que abre a app.
/// </summary>
public sealed class SecureSessionStore : IGotrueSessionPersistence<Session>
{
	const string Key = "supabase.sessao";

	public void SaveSession(Session session) => SaveSessionAsync(session).GetAwaiter().GetResult();

	public void DestroySession() => SecureStorage.Default.Remove(Key);

	public Session? LoadSession() => LoadSessionAsync().GetAwaiter().GetResult();

	public async Task SaveSessionAsync(Session session, CancellationToken cancellationToken = default)
	{
		try
		{
			await SecureStorage.Default.SetAsync(Key, JsonSerializer.Serialize(session));
		}
		catch (Exception e)
		{
			Debug.WriteLine($"[Supabase] Não foi possível guardar a sessão: {e.Message}");
		}
	}

	public Task DestroySessionAsync(CancellationToken cancellationToken = default)
	{
		DestroySession();
		return Task.CompletedTask;
	}

	public async Task<Session?> LoadSessionAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			var json = await SecureStorage.Default.GetAsync(Key);
			return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<Session>(json);
		}
		catch (Exception e)
		{
			// Ex.: a app foi reinstalada e a chave do Keystore mudou. Começa sem sessão.
			Debug.WriteLine($"[Supabase] Sessão guardada ilegível: {e.Message}");
			SecureStorage.Default.Remove(Key);
			return null;
		}
	}
}

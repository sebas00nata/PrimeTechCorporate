using System.Diagnostics;
using Supabase;

namespace BussTrack.Services;

/// <summary>
/// Onde está o servidor do BussTrack (Supabase). A chave é a "publishable": é pública de propósito
/// e só consegue o que as regras da base de dados (RLS) deixam. A chave secreta nunca vem para a app.
/// </summary>
public static class SupabaseConfig
{
	public const string Url = "https://ztakaiyppqqxpqcdwxmf.supabase.co";
	public const string PublishableKey = "sb_publishable_4g309pJf8slownoZR-A0RA_WQh51RiM";
}

/// <summary>
/// O cliente do Supabase, um para a app toda. Arranca fora do ecrã (lê a sessão guardada e,
/// se for preciso, renova-a); quem o usa espera por <see cref="ReadyAsync"/>.
/// </summary>
public sealed class SupabaseConnection
{
	readonly Lazy<Task> _ready;

	public SupabaseConnection()
	{
		Client = new Client(SupabaseConfig.Url, SupabaseConfig.PublishableKey, new SupabaseOptions
		{
			AutoRefreshToken = true,
			AutoConnectRealtime = false,   // o tempo real só vem com o modo condutor
			SessionHandler = new SecureSessionStore(),
		});
		_ready = new Lazy<Task>(() => Task.Run(InitializeAsync));
	}

	public Client Client { get; }

	public Task ReadyAsync() => _ready.Value;

	async Task InitializeAsync()
	{
		try
		{
			await Client.InitializeAsync();
		}
		catch (Exception e)
		{
			// Sem rede, ou sessão guardada que já não serve: a app funciona na mesma sem conta.
			Debug.WriteLine($"[Supabase] Arranque sem sessão: {e.Message}");
		}
	}
}

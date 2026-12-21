using System.Diagnostics;
using System.Text.Json;
using BussTrack.Models;

using Supabase.Functions.Exceptions;
using Supabase.Gotrue;
using Supabase.Gotrue.Exceptions;
using static Supabase.Gotrue.Constants;

namespace BussTrack.Services;

/// <summary>O perfil da conta: nome, plano efetivo ("gratuito" / "premium") e fim da experiência Premium.</summary>
public record AccountProfile(string Name, string Plan, DateTimeOffset? TrialUntil)
{
	public string FirstName => Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? Name;

	/// <summary>"Plano Gratuito", "Plano Premium" ou "Premium · experiência até 18/12".</summary>
	public string PlanText => Plan != "premium"
		? "Plano Gratuito"
		: TrialUntil is { } until && until > DateTimeOffset.Now
			? $"Premium · experiência até {until.ToLocalTime():dd/MM}"
			: "Plano Premium";
}

/// <summary>
/// A conta do passageiro: a mesma no site e na app (Supabase Auth). Todos os métodos que podem falhar
/// devolvem null quando correm bem, ou o texto do erro para mostrar.
/// Terminar a sessão termina só a desta app (o site e outros telemóveis continuam com a deles).
/// </summary>
public sealed class AccountService(SupabaseConnection connection, WelcomeGate welcome)
{
	Supabase.Client Client => connection.Client;

	/// <summary>Dispara (fora do fio principal) quando se entra, sai ou o perfil muda.</summary>
	public event Action? Changed;

	public bool IsSignedIn => Client.Auth.CurrentSession?.User is not null;

	public AccountProfile? Profile { get; private set; }

	/// <summary>No arranque: espera pela sessão guardada e lê o perfil.</summary>
	public async Task InitializeAsync()
	{
		await connection.ReadyAsync();
		if (IsSignedIn)
			await LoadProfileAsync();
		welcome.SessionChanged(IsSignedIn);
		Changed?.Invoke();
	}

	public Task<string?> SignUpAsync(string name, string email, string password, bool premium) => RunAsync(async () =>
	{
		var options = new SignUpOptions
		{
			Data = new Dictionary<string, object>
			{
				["nome"] = name.Trim(),
				["plano"] = premium ? "premium" : "gratuito",
			},
		};
		var state = await Client.Auth.SignUpAsync(SignUpType.Email, email.Trim(), password, options);
		// Sem sessão só se o servidor pedir confirmação do email (no BussTrack está desligada).
		return state.Session?.User is null ? AccountMessages.Generic : null;
	});

	public Task<string?> SignInAsync(string email, string password) => RunAsync(async () =>
	{
		var session = await Client.Auth.SignIn(email.Trim(), password);
		return session?.User is null ? AccountMessages.Generic : null;
	});

	/// <summary>Entra com o código do link do site (busstrack://entrar?codigo=…): uma sessão nova, só desta app.</summary>
	public Task<string?> SignInWithCodeAsync(string code) => RunAsync(async () =>
	{
		SessionTokens? tokens;
		try
		{
			tokens = await Client.Functions.Invoke<SessionTokens>("entrar-com-codigo", options: new Supabase.Functions.Client.InvokeFunctionOptions
			{
				Body = new Dictionary<string, object> { ["codigo"] = code },
			});
		}
		catch (FunctionsException e) when (e.StatusCode is 400)
		{
			return AccountMessages.LinkExpired;
		}
		if (tokens?.AccessToken is null || tokens.RefreshToken is null)
			return AccountMessages.LinkExpired;

		await Client.Auth.SetSession(tokens.AccessToken, tokens.RefreshToken);
		return null;
	});

	public async Task SignOutAsync()
	{
		await connection.ReadyAsync();
		try
		{
			await Client.Auth.SignOut(SignOutScope.Local);
		}
		catch (Exception e)
		{
			// Sem rede: a sessão sai do telemóvel na mesma (a do servidor acaba quando expirar).
			Debug.WriteLine($"[Conta] Sair sem avisar o servidor: {e.Message}");
		}
		Profile = null;
		// As boas-vindas voltam na próxima vez que se abrir a app (não agora, a meio do Perfil).
		welcome.Reset();
		Changed?.Invoke();
	}

	/// <summary>Apaga a conta (e as favoritas guardadas nela). Não dá para desfazer.</summary>
	public async Task<string?> DeleteAccountAsync()
	{
		await connection.ReadyAsync();
		var token = Client.Auth.CurrentSession?.AccessToken;
		if (token is null)
			return AccountMessages.Generic;

		try
		{
			await Client.Functions.Invoke("apagar-conta", token);
		}
		catch (HttpRequestException)
		{
			return AccountMessages.Offline;
		}
		catch (Exception e)
		{
			Debug.WriteLine($"[Conta] Apagar falhou: {e.Message}");
			return AccountMessages.Generic;
		}

		await SignOutAsync();
		return null;
	}

	/// <summary>Corre uma ação de entrada; no fim lê o perfil e avisa quem estiver à escuta.</summary>
	async Task<string?> RunAsync(Func<Task<string?>> action)
	{
		await connection.ReadyAsync();
		string? error;
		try
		{
			error = await action();
		}
		catch (GotrueException e)
		{
			Debug.WriteLine($"[Conta] {e.StatusCode} {e.ErrorCode} {e.Reason}: {e.Message}");
			error = e.Reason is Supabase.Gotrue.Exceptions.FailureHint.Reason.Offline or Supabase.Gotrue.Exceptions.FailureHint.Reason.NetworkError
				? AccountMessages.Offline
				: AccountMessages.ForErrorCode(e.ErrorCode ?? ErrorCodeFromReason(e.Reason));
		}
		catch (HttpRequestException)
		{
			error = AccountMessages.Offline;
		}
		catch (Exception e)
		{
			Debug.WriteLine($"[Conta] Erro: {e}");
			error = AccountMessages.Generic;
		}

		if (error is null)
		{
			await LoadProfileAsync();
			welcome.SessionChanged(IsSignedIn);
			Changed?.Invoke();
		}
		return error;
	}

	static string? ErrorCodeFromReason(Supabase.Gotrue.Exceptions.FailureHint.Reason reason) => reason switch
	{
		Supabase.Gotrue.Exceptions.FailureHint.Reason.UserAlreadyRegistered => "user_already_exists",
		Supabase.Gotrue.Exceptions.FailureHint.Reason.UserBadLogin or Supabase.Gotrue.Exceptions.FailureHint.Reason.UserBadPassword => "invalid_credentials",
		Supabase.Gotrue.Exceptions.FailureHint.Reason.UserBadEmailAddress => "email_address_invalid",
		Supabase.Gotrue.Exceptions.FailureHint.Reason.UserTooManyRequests => "over_request_rate_limit",
		_ => null,
	};

	async Task LoadProfileAsync()
	{
		try
		{
			var response = await Client.Rpc("meu_perfil", new Dictionary<string, object>());
			using var json = JsonDocument.Parse(response.Content ?? "[]");
			if (json.RootElement.ValueKind != JsonValueKind.Array || json.RootElement.GetArrayLength() == 0)
				return;

			var row = json.RootElement[0];
			Profile = new AccountProfile(
				row.GetProperty("nome").GetString() ?? "",
				row.GetProperty("plano").GetString() ?? "gratuito",
				row.TryGetProperty("experiencia_ate", out var until) && until.ValueKind == JsonValueKind.String
					? until.GetDateTimeOffset()
					: null);
		}
		catch (Exception e)
		{
			Debug.WriteLine($"[Conta] Perfil não lido: {e.Message}");
		}
	}

	/// <summary>A resposta da Edge Function entrar-com-codigo.</summary>
	public sealed class SessionTokens
	{
		[System.Text.Json.Serialization.JsonPropertyName("access_token")] public string? AccessToken { get; set; }
		[System.Text.Json.Serialization.JsonPropertyName("refresh_token")] public string? RefreshToken { get; set; }
	}
}

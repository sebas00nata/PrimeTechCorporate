namespace BussTrack.Models;

/// <summary>Os erros das contas (códigos do Supabase Auth) em português, iguais aos do site (busstrack/js/conta.js).</summary>
public static class AccountMessages
{
	public const string Offline = "Sem ligação. Verifica a internet e tenta outra vez.";
	public const string Generic = "Não foi possível. Tenta outra vez daqui a pouco.";
	public const string LinkExpired = "Este link já expirou. Volta ao site e carrega outra vez em Abrir na app.";
	public const string SignedInFromSite = "Sessão iniciada a partir do site.";

	public static string ForErrorCode(string? code) => code switch
	{
		"user_already_exists" or "email_exists" => "Já existe uma conta com este email. Entra com ele.",
		"invalid_credentials" => "Email ou palavra-passe errados.",
		"weak_password" => "A palavra-passe precisa de pelo menos 8 caracteres.",
		"over_request_rate_limit" or "over_email_send_rate_limit" => "Demasiadas tentativas. Espera um minuto e tenta outra vez.",
		"email_address_invalid" => "Este email não parece certo. Exemplo: nome@email.com",
		_ => Generic,
	};
}

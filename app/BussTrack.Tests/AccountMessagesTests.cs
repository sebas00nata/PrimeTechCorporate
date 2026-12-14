using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>Os erros do Supabase Auth em português, iguais aos do site.</summary>
public class AccountMessagesTests
{
	[Theory]
	[InlineData("user_already_exists", "Já existe uma conta com este email. Entra com ele.")]
	[InlineData("email_exists", "Já existe uma conta com este email. Entra com ele.")]
	[InlineData("invalid_credentials", "Email ou palavra-passe errados.")]
	[InlineData("weak_password", "A palavra-passe precisa de pelo menos 8 caracteres.")]
	[InlineData("over_request_rate_limit", "Demasiadas tentativas. Espera um minuto e tenta outra vez.")]
	[InlineData("over_email_send_rate_limit", "Demasiadas tentativas. Espera um minuto e tenta outra vez.")]
	[InlineData("email_address_invalid", "Este email não parece certo. Exemplo: nome@email.com")]
	public void CodigosConhecidos(string code, string text) =>
		Assert.Equal(text, AccountMessages.ForErrorCode(code));

	[Fact]
	public void CodigoDesconhecido_DaUmaMensagemGeral() =>
		Assert.Equal("Não foi possível. Tenta outra vez daqui a pouco.", AccountMessages.ForErrorCode("qualquer_coisa"));

	[Fact]
	public void SemCodigo_DaUmaMensagemGeral() =>
		Assert.Equal("Não foi possível. Tenta outra vez daqui a pouco.", AccountMessages.ForErrorCode(null));

	[Fact]
	public void SemRede() =>
		Assert.Equal("Sem ligação. Verifica a internet e tenta outra vez.", AccountMessages.Offline);
}

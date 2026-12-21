namespace BussTrack.Models;

/// <summary>Onde se guardam sim/não no telemóvel. Na app é o Preferences; nos testes, um dicionário.</summary>
public interface IFlagStore
{
	bool Get(string key, bool fallback);
	void Set(string key, bool value);
}

/// <summary>
/// Decide se a app abre nas boas-vindas (Entrar, Criar conta, Continuar sem conta).
/// Aparecem na primeira abertura e depois de sair da conta; ficam vistas quando se entra,
/// se cria conta ou se escolhe continuar sem conta.
/// </summary>
public sealed class WelcomeGate(IFlagStore store)
{
	public const string Key = "boas_vindas_vistas";

	public bool ShouldShow => !store.Get(Key, false);

	public void MarkSeen() => store.Set(Key, true);

	/// <summary>Depois de sair da conta: as boas-vindas voltam na próxima abertura.</summary>
	public void Reset() => store.Set(Key, false);

	/// <summary>
	/// Chamado pela conta a cada mudança. Com sessão iniciada, venha de onde vier (boas-vindas,
	/// Perfil ou link do site), as boas-vindas ficam vistas. Sair trata-se no Reset.
	/// </summary>
	public void SessionChanged(bool signedIn)
	{
		if (signedIn)
			MarkSeen();
	}
}

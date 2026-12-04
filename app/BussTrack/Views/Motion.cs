namespace BussTrack.Views;

/// <summary>
/// Respeita a opção do Android "Remover animações" (Acessibilidade) e "Escala de duração de animação = 0"
/// (Opções de programador). As animações do MAUI (FadeTo, TranslateTo...) já acabam logo nesse caso;
/// aqui tratamos das pausas entre elementos (o efeito "cascata"), que senão continuavam a atrasar o ecrã.
/// </summary>
static class Motion
{
	static bool? _reduced;

	/// <summary>true quando a pessoa pediu ao Android para não mostrar animações.</summary>
	public static bool IsReduced => _reduced ??= ReadSystemSetting();

	/// <summary>Volta a ler a definição (ex.: quando a app volta ao primeiro plano).</summary>
	public static void Refresh() => _reduced = null;

	/// <summary>Uma pausa de animação: não espera nada quando as animações estão desligadas.</summary>
	public static Task Pause(int milliseconds) =>
		IsReduced || milliseconds <= 0 ? Task.CompletedTask : Task.Delay(milliseconds);

	static bool ReadSystemSetting()
	{
#if ANDROID
		try
		{
			var resolver = Android.App.Application.Context.ContentResolver;
			var scale = Android.Provider.Settings.Global.GetFloat(
				resolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f);
			return scale == 0f;
		}
		catch
		{
			return false;
		}
#else
		return false;
#endif
	}
}

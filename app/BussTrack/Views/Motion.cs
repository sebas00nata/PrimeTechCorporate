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

	const string EntranceAnimation = "entrada";
	const double EntranceFadeMs = 260;
	const double EntranceMoveMs = 340;
	const double EntranceStaggerMs = 45;
	const double EntranceRise = 12;

	/// <summary>
	/// A entrada de um ecrã, igual em todos: as vistas sobem um pouco e aparecem, uma a seguir à outra.
	/// Só opacidade e deslocação (nada é medido). Cada vista volta à opacidade que tinha (há cartões esbatidos).
	/// </summary>
	/// <param name="owner">Quem guarda a animação: serve para a acabar com <see cref="FinishEntrance"/>.</param>
	public static Task Enter(VisualElement owner, IEnumerable<VisualElement> views)
	{
		FinishEntrance(owner);
		var items = views.Where(v => v.IsVisible).Select(v => (View: v, v.Opacity)).ToList();
		if (IsReduced || items.Count == 0)
			return Task.CompletedTask;

		var total = EntranceMoveMs + EntranceStaggerMs * (items.Count - 1);
		var all = new Animation();
		for (var i = 0; i < items.Count; i++)
		{
			var (view, opacity) = items[i];
			var start = EntranceStaggerMs * i;
			view.Opacity = 0;
			view.TranslationY = EntranceRise;
			all.Add(start / total, (start + EntranceFadeMs) / total, new Animation(o => view.Opacity = o, 0, opacity, Easing.CubicOut));
			all.Add(start / total, Math.Min(1, (start + EntranceMoveMs) / total), new Animation(y => view.TranslationY = y, EntranceRise, 0, Easing.CubicOut));
		}

		var done = new TaskCompletionSource();
		all.Commit(owner, EntranceAnimation, 16, (uint)total, finished: (_, _) =>
		{
			// Cancelada também acaba no estado final: nunca fica nada invisível.
			foreach (var (view, opacity) in items)
			{
				view.Opacity = opacity;
				view.TranslationY = 0;
			}
			done.TrySetResult();
		});
		return done.Task;
	}

	/// <summary>Se a entrada ainda estiver a correr, salta logo para o fim.</summary>
	public static void FinishEntrance(VisualElement owner) => owner.AbortAnimation(EntranceAnimation);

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

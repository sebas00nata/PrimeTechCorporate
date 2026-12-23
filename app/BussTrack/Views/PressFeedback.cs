namespace BussTrack.Views;

/// <summary>
/// Resposta ao toque, igual em toda a app: a vista encolhe um pouco e volta, para se perceber que o toque
/// contou. Só mexe na escala (nada é medido) e a ação do botão começa logo, sem esperar.
/// Liga-se com <c>views:PressFeedback.IsEnabled="True"</c>; os botões com o estilo BtToggle já o trazem.
/// </summary>
public static class PressFeedback
{
	const string AnimationName = "toque";
	const double PressedScale = 0.97;
	const uint DownMs = 70;
	const uint UpMs = 220;

	public static readonly BindableProperty IsEnabledProperty = BindableProperty.CreateAttached(
		"IsEnabled", typeof(bool), typeof(PressFeedback), false, propertyChanged: OnIsEnabledChanged);

	/// <summary>O reconhecedor que pusemos na vista, para o conseguir tirar.</summary>
	static readonly BindableProperty RecognizerProperty = BindableProperty.CreateAttached(
		"Recognizer", typeof(TapGestureRecognizer), typeof(PressFeedback), null);

	public static bool GetIsEnabled(BindableObject view) => (bool)view.GetValue(IsEnabledProperty);
	public static void SetIsEnabled(BindableObject view, bool value) => view.SetValue(IsEnabledProperty, value);

	static void OnIsEnabledChanged(BindableObject bindable, object oldValue, object newValue)
	{
		if (bindable is not View view)
			return;
		if (view.GetValue(RecognizerProperty) is TapGestureRecognizer old)
		{
			view.HandlerChanged -= OnHandlerChanged;
			view.GestureRecognizers.Remove(old);
			view.ClearValue(RecognizerProperty);
		}
		if (newValue is not true)
			return;
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => Play(view);
		view.SetValue(RecognizerProperty, tap);
		view.GestureRecognizers.Add(tap);
		view.HandlerChanged += OnHandlerChanged;
	}

	/// <summary>
	/// Com um teclado (Enter) o MAUI só chama o primeiro toque da vista, e esse tem de ser a ação do botão.
	/// O estilo liga-nos antes de a página pôr a ação: quando a vista chega ao ecrã, passamos para o fim.
	/// </summary>
	static void OnHandlerChanged(object? sender, EventArgs e)
	{
		if (sender is not View { Handler: not null } view || view.GetValue(RecognizerProperty) is not TapGestureRecognizer tap)
			return;
		var all = view.GestureRecognizers;
		if (all.Count > 0 && ReferenceEquals(all[^1], tap))
			return;
		all.Remove(tap);
		all.Add(tap);
	}

	static void Play(View view)
	{
		if (Motion.IsReduced || view.Handler is null) // a ação pode já ter tirado a vista do ecrã
			return;
		const double total = DownMs + UpMs;
		const double down = DownMs / total;
		view.AbortAnimation(AnimationName);
		new Animation
		{
			{ 0, down, new Animation(s => view.Scale = s, 1, PressedScale, Easing.CubicOut) },
			{ down, 1, new Animation(s => view.Scale = s, PressedScale, 1, Easing.CubicOut) },
		}.Commit(view, AnimationName, 16, (uint)total, finished: (_, _) => view.Scale = 1);
	}
}

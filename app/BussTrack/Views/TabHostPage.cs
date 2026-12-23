using BussTrack.Controls;
using BussTrack.Models;
using Microsoft.Extensions.DependencyInjection;

namespace BussTrack.Views;

/// <summary>
/// A única página da app: tem as vistas dos 5 separadores montadas umas por cima das outras e uma só
/// barra de vidro por cima de tudo. Trocar de separador não troca páginas: a vista antiga sai do ecrã
/// com <see cref="VisualElement.TranslationX"/> e a nova vem para o sítio. Isto só muda onde as vistas são
/// desenhadas, por isso o Android não volta a medir nem a posicionar nada (com o Shell a trocar páginas,
/// cada troca custava 80–355 ms no Galaxy A14).
/// </summary>
/// <remarks>
/// Nunca esconder as vistas com IsVisible (no Android volta a medir tudo) nem com InputTransparent
/// (no Mapa destruía a superfície do mapa). O mapa é uma SurfaceView, que acompanha a translação.
/// </remarks>
public class TabHostPage : ContentPage
{
	/// <summary>Longe o bastante para as vistas escondidas ficarem fora do ecrã em qualquer tamanho ou rotação.</summary>
	const double HiddenOffset = 20000;

	/// <summary>Espera depois de o Início aparecer, antes de preparar os outros separadores.</summary>
	static readonly TimeSpan PrepareDelay = TimeSpan.FromSeconds(1.5);

	/// <summary>Pausa entre preparar um separador e o seguinte, para o ecrã respirar.</summary>
	static readonly TimeSpan PrepareGap = TimeSpan.FromMilliseconds(400);

	/// <summary>Ordem pela qual os separadores são preparados em segundo plano (o Mapa é o mais pesado).</summary>
	static readonly string[] PrepareOrder = ["mapa", "linhas", "horarios", "perfil"];

	readonly IServiceProvider _services;
	readonly Grid _root = new();
	readonly GlassTabBar _bar = new();
	readonly Dictionary<string, TabView> _views = [];
	TabView _current;
	bool _preparing;

	public static TabHostPage? Current { get; private set; }

	/// <summary>Vai para o separador indicado (ex.: "mapa"), com a página a deslizar. Para usar a partir das vistas.</summary>
	public static void Go(string route) => Current?.SlideTo(route);

	public TabHostPage(IServiceProvider services)
	{
		Current = this;
		_services = services;

		_bar.TabTapped += (_, route) => SlideTo(route);
		_root.Add(_bar);
		Content = _root;

		_current = GetOrCreate("inicio");
		_current.TranslationX = 0;
		SetHiddenForAccessibility(_current, hidden: false);
		_bar.Selected = _current.Route;

		Loaded += OnFirstLoaded;
	}

	/// <summary>A vista do separador; cria-a (fora do ecrã) se ainda não existir.</summary>
	internal TabView GetOrCreate(string route)
	{
		if (_views.TryGetValue(route, out var existing))
			return existing;

		TabView view = route switch
		{
			"inicio" => _services.GetRequiredService<HomePage>(),
			"linhas" => _services.GetRequiredService<LinesPage>(),
			"mapa" => _services.GetRequiredService<MapPage>(),
			"horarios" => _services.GetRequiredService<SchedulesPage>(),
			"perfil" => _services.GetRequiredService<ProfilePage>(),
			_ => throw new ArgumentException($"Separador desconhecido: {route}", nameof(route)),
		};
		view.TranslationX = HiddenOffset;
		view.HandlerChanged += (_, _) => SetHiddenForAccessibility(view, hidden: view != _current);
		_views[route] = view;
		// A barra fica sempre por cima: as vistas entram antes dela.
		_root.Children.Insert(_root.Children.Count - 1, view);
		return view;
	}

	/// <summary>
	/// Troca de separador com a página nova a entrar pelo lado (toque na barra ou <see cref="Go"/>).
	/// Vem da direita se o separador está à direita na barra, e da esquerda se está à esquerda; mesmo
	/// que fique longe (Início → Perfil) só se mexem as duas páginas, a que sai e a que entra.
	/// Usa a mesma animação do fim de um deslize: só muda o <see cref="VisualElement.TranslationX"/>,
	/// por isso o Android não volta a medir nem a desenhar as páginas. O destaque da barra desliza ao
	/// mesmo tempo e com a mesma duração. O separador novo só "aparece" (<see cref="TabView.OnTabAppearing"/>)
	/// no fim, para o trabalho dele não atrasar as imagens da animação.
	/// </summary>
	public void SlideTo(string route)
	{
		FinishSettle(); // outro toque a meio de uma animação: acaba a anterior primeiro
		var from = CurrentIndex;
		var to = Array.IndexOf(Order, route);
		if (route == _current.Route || to < 0)
			return;
		if (Motion.IsReduced || Width <= 0 || from < 0)
		{
			Show(route);
			return;
		}

		var next = GetOrCreate(route);
		_ = next.EnsurePreparedAsync();
		next.PlayEntrance();
		_swipeNext = next;
		_swipeWidth = Width;
		var direction = to > from ? 1 : -1;
		_bar.Selected = route; // o destaque começa já a deslizar

		(_settleNext, _settleCommit) = (next, true);
		_settling = true;
		var target = -direction * _swipeWidth;
		new Animation(t => PlacePages(target * t, direction), 0, 1, Easing.CubicOut)
			.Commit(this, SettleAnimation, 16, GlassTabBar.SlideMs,
				finished: (_, _) =>
				{
					if (_settling)
						FinishSwipe();
				});
	}

	/// <summary>Troca de separador na mesma imagem: só desloca vistas, não mede nada.</summary>
	public void Show(string route)
	{
		FinishSettle(); // um toque na barra a meio da animação de um deslize: acaba-a primeiro
		if (route == _current.Route)
			return;
		if (_swipeNext is { } pending && pending.Route != route)
		{
			pending.TranslationX = HiddenOffset;
			_swipeNext = null;
		}

		var old = _current;
		var next = GetOrCreate(route);
		_ = next.EnsurePreparedAsync();
		next.PlayEntrance();

		old.IsShown = false;
		Motion.FinishEntrance(old);
		old.OnTabDisappearing();
		HideKeyboard();

		_current = next;
		old.TranslationX = HiddenOffset;
		next.TranslationX = 0;
		SetHiddenForAccessibility(old, hidden: true);
		SetHiddenForAccessibility(next, hidden: false);
		_bar.Selected = route;

		next.IsShown = true;
		next.OnTabAppearing();
		SemanticScreenReader.Default.Announce(next.TabTitle);
	}

	// ===== Deslize entre separadores (o gesto vem da MainActivity: Platforms/Android/TabSwipeGesture.cs) =====
	// Só se mexe no TranslationX da página atual e da do lado: nada é medido outra vez.
	// Ver planeamento/specs/2026-12-11-deslize-separadores-design.md.

	/// <summary>Os separadores pela ordem da barra.</summary>
	static readonly string[] Order = ["inicio", "linhas", "mapa", "horarios", "perfil"];

	/// <summary>Altura da cápsula da barra mais a margem de baixo: no Mapa só se desliza aqui.</summary>
	const double BarTouchHeight = 84;

	const string SettleAnimation = "deslize";

	TabView? _swipeNext;
	double _swipeWidth;
	bool _settling;

	int CurrentIndex => Array.IndexOf(Order, _current.Route);

	/// <summary>Pode começar um deslize num toque a esta altura (dp a contar do cimo da página)?</summary>
	internal bool CanSwipe(double yDp) =>
		_current.Route != "mapa" || yDp >= Height - BarTouchHeight; // no Mapa, arrastar mexe o mapa

	internal void BeginSwipe()
	{
		FinishSettle();
		_swipeWidth = Width;
		_swipeNext = null;
	}

	/// <summary>O dedo andou <paramref name="dxDp"/> desde que o deslize começou.</summary>
	internal void UpdateSwipe(double dxDp)
	{
		if (_swipeWidth <= 0)
			return;
		var index = CurrentIndex;
		var offset = TabSwipeMath.Follow(dxDp, index, Order.Length);
		var direction = TabSwipeMath.Direction(dxDp);
		var target = index + direction;
		var neighbour = direction != 0 && target >= 0 && target < Order.Length ? Order[target] : null;

		if (_swipeNext?.Route != neighbour)
		{
			// Mudou de sentido (ou chegou à ponta): a página que estava a entrar volta para fora do ecrã.
			if (_swipeNext is not null)
			{
				_swipeNext.TranslationX = HiddenOffset;
				_swipeNext.CancelEntrance();
			}
			_swipeNext = neighbour is null ? null : GetOrCreate(neighbour);
			if (_swipeNext is not null)
			{
				_ = _swipeNext.EnsurePreparedAsync();
				_swipeNext.PlayEntrance();
			}
		}

		PlaceSwipe(offset, direction);
	}

	/// <summary>O dedo largou: acaba de trocar (ou volta ao sítio) com uma animação curta.</summary>
	internal void EndSwipe(double dxDp, double velocityDpPerSecond)
	{
		var offset = TabSwipeMath.Follow(dxDp, CurrentIndex, Order.Length);
		var direction = TabSwipeMath.Direction(dxDp);
		var next = _swipeNext;
		var commit = TabSwipeMath.ShouldCommit(dxDp, velocityDpPerSecond, _swipeWidth, next is not null);
		var target = commit ? -direction * _swipeWidth : 0;

		(_settleNext, _settleCommit) = (next, commit);
		if (Motion.IsReduced)
		{
			FinishSwipe();
			return;
		}
		_settling = true;
		new Animation(t => PlaceSwipe(offset + (target - offset) * t, direction), 0, 1, Easing.CubicOut)
			.Commit(this, SettleAnimation, 16, TabSwipeMath.SettleMs(target - offset, _swipeWidth),
				finished: (_, _) =>
				{
					if (_settling)
						FinishSwipe(); // cancelada também acaba no estado final
				});
	}

	TabView? _settleNext;
	bool _settleCommit;

	/// <summary>Se a animação do fim de um deslize estiver a correr, salta logo para o fim.</summary>
	internal void FinishSettle()
	{
		if (!_settling)
			return;
		this.AbortAnimation(SettleAnimation);
		if (_settling)
			FinishSwipe();
	}

	void PlaceSwipe(double offset, int direction)
	{
		PlacePages(offset, direction);
		_bar.ShowProgress(TabSwipeMath.IndicatorProgress(CurrentIndex, offset, _swipeWidth, Order.Length));
	}

	/// <summary>Põe a página atual em <paramref name="offset"/> e a do lado colada a ela.</summary>
	void PlacePages(double offset, int direction)
	{
		_current.TranslationX = offset;
		if (_swipeNext is not null)
			_swipeNext.TranslationX = offset + direction * _swipeWidth;
	}

	void FinishSwipe()
	{
		var (next, commit) = (_settleNext, _settleCommit);
		_settleNext = null;
		_settling = false;
		_swipeNext = null;
		if (commit && next is not null)
		{
			Show(next.Route); // a antiga sai do ecrã, a nova fica no sítio, e o resto como num toque
			return;
		}
		if (next is not null && next != _current)
		{
			next.TranslationX = HiddenOffset;
			next.CancelEntrance();
		}
		_current.TranslationX = 0;
		_bar.EndProgress();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_current.IsShown = true;
		_current.OnTabAppearing();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_current.IsShown = false;
		_current.OnTabDisappearing();
	}

	void OnFirstLoaded(object? sender, EventArgs e)
	{
		Loaded -= OnFirstLoaded;
		_ = PrepareRemainingAsync();
	}

	/// <summary>
	/// Depois de o Início aparecer, cria e prepara os outros separadores, um de cada vez e fora do ecrã,
	/// para até a primeira visita a cada um ser imediata. Um separador tocado antes disso já existe e salta-se.
	/// </summary>
	async Task PrepareRemainingAsync()
	{
		if (_preparing)
			return;
		_preparing = true;
		await Task.Delay(PrepareDelay);
		foreach (var route in PrepareOrder)
		{
			if (_views.ContainsKey(route))
				continue;
			var view = GetOrCreate(route);
			try
			{
				await view.EnsurePreparedAsync();
			}
			catch (Exception ex)
			{
				// Preparar é só uma ajuda: se falhar, o separador prepara-se quando se abrir.
				System.Diagnostics.Debug.WriteLine($"[separadores] preparar {route} falhou: {ex.Message}");
			}
			await Task.Delay(PrepareGap);
		}
	}

	/// <summary>
	/// Esconde (ou volta a mostrar) a vista ao TalkBack. Fora do ecrã não se vê nem recebe toques,
	/// mas o leitor de ecrã continuava a lê-la. Não obriga o Android a medir nada.
	/// </summary>
	static void SetHiddenForAccessibility(View view, bool hidden)
	{
#if ANDROID
		if (view.Handler?.PlatformView is Android.Views.View native)
			native.ImportantForAccessibility = hidden
				? Android.Views.ImportantForAccessibility.NoHideDescendants
				: Android.Views.ImportantForAccessibility.Auto;
#endif
	}

	/// <summary>Fecha o teclado, para não ficar aberto por cima de outro separador.</summary>
	static void HideKeyboard()
	{
#if ANDROID
		var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
		var focus = activity?.CurrentFocus;
		if (activity?.GetSystemService(Android.Content.Context.InputMethodService) is Android.Views.InputMethods.InputMethodManager input
			&& activity.Window?.DecorView?.WindowToken is { } token)
		{
			input.HideSoftInputFromWindow(token, Android.Views.InputMethods.HideSoftInputFlags.None);
		}
		focus?.ClearFocus();
#endif
	}
}

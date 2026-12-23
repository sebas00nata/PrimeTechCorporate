using BussTrack.Models;
using BussTrack.Services;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace BussTrack.Views;

/// <summary>
/// Painel lateral das linhas (abre com o botão "Linhas", à esquerda do mapa):
/// <list type="bullet">
/// <item>mostra todas as linhas, com as favoritas (★) em primeiro lugar;</item>
/// <item>a linha que está no mapa fica destacada com a cor dela;</item>
/// <item>toca numa linha para a ver no mapa, ou <b>arrasta-a</b> do painel para o mapa.</item>
/// </list>
/// </summary>
public partial class MapPage
{
	const string StarColor = "#FFC21A";      // amarelo da estrela das favoritas
	const double PanelHiddenOffset = 24;     // o painel esconde-se um pouco além da sua largura

	readonly Dictionary<BusRoute, View> _routeChipViews = [];
	int _shownFavoritesVersion = -1; // as favoritas podem mudar no Perfil: ver OnTabAppearing
	int _panelAnimation;      // muda sempre que o painel começa a abrir ou a fechar
	DateTime _starTappedAt;   // um toque na estrela não conta como toque na linha

	/// <summary>As rotas com as favoritas primeiro (as outras ficam pela ordem de sempre).</summary>
	IEnumerable<BusRoute> RoutesFavoritesFirst() =>
		_routes.OrderBy(r => FavoriteLines.Contains(r.Number) ? 0 : 1);

	// ===== Abrir e fechar =====

	void OnLinesPanelButtonTapped(object? sender, TappedEventArgs e)
	{
		_ = PressAsync(LinesPanelButton);
		_ = OpenLinesPanelAsync();
	}

	void OnLinesPanelCloseTapped(object? sender, TappedEventArgs e) => _ = CloseLinesPanelAsync();

	/// <summary>O painel entra pela esquerda com um ressalto; as linhas aparecem uma a uma.</summary>
	async Task OpenLinesPanelAsync()
	{
		var animation = ++_panelAnimation;
		HideZoomScale(); // o painel ficava por cima da escala
		if (StopCard.IsVisible)
			_ = CloseStopCardAsync(); // o cartão ficava por baixo do painel

		RefreshLinesPanel();
		LinesPanel.CancelAnimations();
		LinesPanel.Opacity = 1;
		LinesPanel.TranslationX = -(LinesPanel.WidthRequest + PanelHiddenOffset);
		LinesPanel.IsVisible = true;
		LinesPanelButton.InputTransparent = true;
		_ = LinesPanelButton.FadeToAsync(0, 150);
		_ = LinesPanel.TranslateToAsync(0, 0, 420, Easing.SpringOut);

		var rows = LinesPanelList.Children.OfType<VisualElement>().ToList();
		foreach (var row in rows)
		{
			row.Opacity = 0;
			row.TranslationX = -30;
		}
		await Motion.Pause(90);
		foreach (var row in rows)
		{
			if (animation != _panelAnimation)
			{
				row.Opacity = 1;
				row.TranslationX = 0;
				continue;
			}
			_ = row.FadeToAsync(1, 180, Easing.SinOut);
			_ = row.TranslateToAsync(0, 0, 300, Easing.CubicOut);
			await Motion.Pause(35);
		}
	}

	async Task CloseLinesPanelAsync()
	{
		if (!LinesPanel.IsVisible)
			return;
		var animation = ++_panelAnimation;
		LinesPanel.CancelAnimations();
		LinesPanelButton.InputTransparent = false;
		_ = LinesPanelButton.FadeToAsync(1, 200);
		await LinesPanel.TranslateToAsync(-(LinesPanel.Width + PanelHiddenOffset), 0, 240, Easing.CubicIn);
		if (animation == _panelAnimation)
			LinesPanel.IsVisible = false;
	}

	// ===== Conteúdo do painel =====

	/// <summary>Volta a montar a lista: linha no mapa (se houver), favoritas e as outras.</summary>
	void RefreshLinesPanel()
	{
		LinesPanelList.Children.Clear();

		if (_selectedRoute is not null)
			LinesPanelList.Children.Add(CreateOnMapStatus(_selectedRoute));

		var favorites = _routes.Where(r => FavoriteLines.Contains(r.Number)).ToList();
		var others = _routes.Where(r => !FavoriteLines.Contains(r.Number)).ToList();

		if (favorites.Count > 0)
		{
			LinesPanelList.Children.Add(CreateSectionLabel("Favoritas"));
			foreach (var route in favorites)
				LinesPanelList.Children.Add(CreateLineRow(route));
		}

		if (others.Count > 0)
		{
			LinesPanelList.Children.Add(CreateSectionLabel(favorites.Count > 0 ? "Outras linhas" : "Todas as linhas"));
			if (favorites.Count == 0)
			{
				LinesPanelList.Children.Add(new Label
				{
					Text = "Toca na estrela de uma linha para a guardar nas favoritas.",
					Style = Theme.Get<Style>("BtCardSubtitle"),
					FontSize = 12,
					LineBreakMode = LineBreakMode.WordWrap,
					Margin = new Thickness(4, 0, 4, 2),
				});
			}
			foreach (var route in others)
				LinesPanelList.Children.Add(CreateLineRow(route));
		}
	}

	static Label CreateSectionLabel(string text) => new()
	{
		Text = text.ToUpperInvariant(),
		Style = Theme.Get<Style>("BtSectionLabel"),
		FontSize = 12,
		Margin = new Thickness(4, 8, 4, 0),
	};

	/// <summary>Faixa no topo: que linha está no mapa, com um botão para a tirar.</summary>
	View CreateOnMapStatus(BusRoute route)
	{
		var color = MauiColor.FromArgb(route.Color);
		var remove = new Border
		{
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
			BackgroundColor = MauiColor.FromArgb("#33000000"),
			Padding = new Thickness(12, 6),
			VerticalOptions = LayoutOptions.Center,
			Content = new Label
			{
				Text = "Tirar",
				FontFamily = "OpenSansSemibold",
				FontSize = 13,
				TextColor = Theme.Get<MauiColor>("BtTextLight"),
			},
		};
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => SelectRoute(route); // tocar na rota escolhida tira-a do mapa
		remove.GestureRecognizers.Add(tap);

		var grid = new Grid
		{
			ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
			ColumnSpacing = 10,
		};
		grid.Add(new Border
		{
			WidthRequest = 10,
			HeightRequest = 10,
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
			BackgroundColor = color,
			VerticalOptions = LayoutOptions.Center,
		}, 0);
		grid.Add(new Label
		{
			Text = $"No mapa: linha {route.Number}",
			FontFamily = "OpenSansSemibold",
			FontAttributes = FontAttributes.Bold,
			FontSize = 14,
			TextColor = Theme.Get<MauiColor>("BtTextPrimary"),
			VerticalOptions = LayoutOptions.Center,
		}, 1);
		grid.Add(remove, 2);

		return new Border
		{
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
			StrokeThickness = 1,
			Stroke = color,
			BackgroundColor = color.WithAlpha(0.15f),
			Padding = new Thickness(12, 8, 8, 8),
			Margin = new Thickness(0, 0, 0, 2),
			Content = grid,
		};
	}

	/// <summary>
	/// Uma linha do painel: número com a cor da linha, nome, nº de paragens e a estrela das favoritas.
	/// A que está no mapa fica com o contorno e o fundo na cor dela.
	/// </summary>
	View CreateLineRow(BusRoute route)
	{
		var selected = route == _selectedRoute;
		var color = MauiColor.FromArgb(route.Color);

		var badge = new Border
		{
			BackgroundColor = color,
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
			Padding = new Thickness(8, 6),
			MinimumWidthRequest = 52,
			VerticalOptions = LayoutOptions.Center,
			Content = new Label
			{
				Text = route.Number,
				FontFamily = "OpenSansSemibold",
				FontAttributes = FontAttributes.Bold,
				FontSize = 16,
				TextColor = Theme.Get<MauiColor>("BtOnAccent"),
				HorizontalOptions = LayoutOptions.Center,
			},
		};

		var text = new VerticalStackLayout
		{
			Spacing = 2,
			VerticalOptions = LayoutOptions.Center,
			Children =
			{
				new Label
				{
					Text = route.Name,
					FontFamily = "OpenSansSemibold",
					FontSize = 14,
					TextColor = Theme.Get<MauiColor>("BtTextPrimary"),
					LineBreakMode = LineBreakMode.WordWrap,
				},
				new Label
				{
					Text = selected ? $"No mapa · {route.Stops.Count} paragens" : $"{route.Stops.Count} paragens",
					FontSize = 12,
					TextColor = Theme.Get<MauiColor>(selected ? "BtTextLight" : "BtTextSoft"),
				},
			},
		};

		var star = CreateStar(route);

		var grid = new Grid
		{
			ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
			ColumnSpacing = 12,
		};
		grid.Add(badge, 0);
		grid.Add(text, 1);
		grid.Add(star, 2);

		var row = new Border
		{
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
			StrokeThickness = selected ? 2 : 1,
			Stroke = selected ? color : Theme.Get<MauiColor>("BtCardBorder"),
			BackgroundColor = selected ? color.WithAlpha(0.16f) : MauiColor.FromArgb("#66050E19"),
			Padding = new Thickness(10, 10, 2, 10),
			Content = grid,
		};

		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => OnLineRowTapped(route, row);
		row.GestureRecognizers.Add(tap);

		var pan = new PanGestureRecognizer();
		pan.PanUpdated += (_, e) => OnLineRowPanned(route, row, e);
		row.GestureRecognizers.Add(pan);
		return row;
	}

	/// <summary>Estrela: contorno cinzento normal, amarela cheia nas favoritas. Tocar marca ou desmarca.</summary>
	View CreateStar(BusRoute route)
	{
		var favorite = FavoriteLines.Contains(route.Number);
		var star = new Image
		{
			Source = favorite ? "ic_star.png" : "ic_star_outline.png",
			WidthRequest = 24,
			HeightRequest = 24,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
		};
		// Área de toque maior do que a estrela (48x48, o mínimo do Android), para ser fácil acertar com o dedo.
		var target = new Grid { WidthRequest = 48, HeightRequest = 48, VerticalOptions = LayoutOptions.Center, Children = { star } };
		SemanticProperties.SetDescription(target, StarDescription(route, favorite));
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => _ = ToggleFavoriteAsync(route, target, star);
		target.GestureRecognizers.Add(tap);
		return target;
	}

	static string StarDescription(BusRoute route, bool favorite) =>
		favorite ? $"Tirar a linha {route.Number} das favoritas" : $"Guardar a linha {route.Number} nas favoritas";

	/// <summary>A estrela "salta" e roda; pouco depois a lista reordena (favoritas primeiro).</summary>
	async Task ToggleFavoriteAsync(BusRoute route, View target, Image star)
	{
		_starTappedAt = DateTime.UtcNow;
		var favorite = FavoriteLines.Toggle(route.Number);
		star.Source = favorite ? "ic_star.png" : "ic_star_outline.png";
		SemanticProperties.SetDescription(target, StarDescription(route, favorite));
		SemanticScreenReader.Announce(favorite ? $"Linha {route.Number} nas favoritas" : $"Linha {route.Number} tirada das favoritas");

		star.CancelAnimations();
		star.Scale = favorite ? 0.4 : 1.3;
		star.Rotation = favorite ? -40 : 0;
		await Task.WhenAll(
			star.ScaleToAsync(1, 380, Easing.SpringOut),
			star.RotateToAsync(0, 380, Easing.SpringOut));

		RebuildRouteChips();
		RefreshLinesPanel();
	}

	void OnLineRowTapped(BusRoute route, View row)
	{
		if ((DateTime.UtcNow - _starTappedAt).TotalMilliseconds < 400)
			return; // foi a estrela
		_ = PressAsync(row);
		SelectRoute(route);
		_ = CloseLinesPanelAsync();
	}

	/// <summary>Só os botões das rotas do cartão de cima (sem mexer no mapa).</summary>
	void RebuildRouteChips()
	{
		_shownFavoritesVersion = FavoriteLines.Version;
		RouteChips.Children.Clear();
		_routeChipViews.Clear();
		foreach (var route in RoutesFavoritesFirst())
		{
			var chip = CreateRouteChip(route);
			_routeChipViews[route] = chip;
			RouteChips.Children.Add(chip);
		}
	}

	// ===== Arrastar uma linha para o mapa =====

	// Enquanto se arrasta: uma cópia da linha ("fantasma") segue o dedo por cima de tudo, o painel fica
	// transparente e uma moldura tracejada mostra que se pode largar no mapa. Ao largar sobre o mapa,
	// o fantasma é "engolido" e a linha aparece no mapa; largada no painel, volta ao sítio.
	const double DragStallSeconds = 4; // sem movimento do dedo durante isto, o arrasto é cancelado
	BusRoute? _dragRoute;
	View? _dragRow;
	Border? _dragGhost;
	bool _dragOverMap;
	DateTime _dragLastUpdate;

	void OnLineRowPanned(BusRoute route, View row, PanUpdatedEventArgs e)
	{
		switch (e.StatusType)
		{
			case GestureStatus.Started:
				StartLineDrag(route, row);
				break;
			case GestureStatus.Running when _dragRoute == route:
				MoveLineDrag(e.TotalX, e.TotalY);
				break;
			case GestureStatus.Completed when _dragRoute == route:
				_ = EndLineDragAsync(dropped: true);
				break;
			case GestureStatus.Canceled when _dragRoute == route:
				_ = EndLineDragAsync(dropped: false); // ex.: afinal era para fazer scroll na lista
				break;
		}
	}

	void StartLineDrag(BusRoute route, View row)
	{
		if (_dragGhost is not null)
			DragLayer.Children.Remove(_dragGhost); // um arrasto anterior que não acabou bem

		var color = MauiColor.FromArgb(route.Color);
		var start = PositionInRoot(row);
		var ghost = CreateDragGhost(route, color);
		AbsoluteLayout.SetLayoutBounds(ghost, new Rect(start.X, start.Y, row.Width, AbsoluteLayout.AutoSize));
		DragLayer.Children.Add(ghost);

		_dragRoute = route;
		_dragRow = row;
		_dragGhost = ghost;
		_dragOverMap = false;
		_dragLastUpdate = DateTime.UtcNow;

#if ANDROID
		// A partir daqui o gesto é nosso: sem isto, ao arrastar na vertical a lista do painel
		// "roubava" o dedo para fazer scroll e a linha ficava parada a meio.
		if (row.Handler?.PlatformView is Android.Views.View native)
			native.Parent?.RequestDisallowInterceptTouchEvent(true);
#endif

		// Salvaguarda: se o Android deixar de mandar notícias do dedo (gesto roubado ou perdido),
		// o arrasto é cancelado e a linha volta ao sítio, em vez de ficar presa no ecrã.
		Dispatcher.StartTimer(TimeSpan.FromMilliseconds(500), () =>
		{
			if (_dragRoute != route)
				return false;
			if ((DateTime.UtcNow - _dragLastUpdate).TotalSeconds < DragStallSeconds)
				return true;
			_ = EndLineDragAsync(dropped: false);
			return false;
		});

		// A linha "levanta": cresce, inclina-se um pouco e ganha sombra.
		_ = ghost.ScaleToAsync(1.05, 180, Easing.SpringOut);
		_ = ghost.RotateToAsync(-2, 180, Easing.CubicOut);
		_ = row.FadeToAsync(0.3, 120);
		_ = LinesPanel.FadeToAsync(0.6, 200);

		DropZone.Stroke = new SolidColorBrush(color);
		DropZone.Opacity = 0;
		DropZone.IsVisible = true;
		_ = DropZone.FadeToAsync(0.45, 200);

		DropHintLabel.Text = $"Larga no mapa para ver a linha {route.Number}";
		SetDropHintActive(false, color);
		DropHint.Opacity = 0;
		DropHint.TranslationY = -10;
		DropHint.IsVisible = true;
		_ = DropHint.FadeToAsync(1, 200);
		_ = DropHint.TranslateToAsync(0, 0, 260, Easing.CubicOut);
	}

	void MoveLineDrag(double totalX, double totalY)
	{
		if (_dragGhost is not { } ghost || _dragRow is not { } row || _dragRoute is not { } route)
			return;
		_dragLastUpdate = DateTime.UtcNow;
		ghost.TranslationX = totalX;
		ghost.TranslationY = totalY;

		// Está sobre o mapa quando o meio do fantasma já passou a borda direita do painel (com folga).
		var start = AbsoluteLayout.GetLayoutBounds(ghost);
		var centerX = start.X + row.Width / 2 + totalX;
		var overMap = centerX > LinesPanel.X + LinesPanel.Width * 0.85;
		if (overMap == _dragOverMap)
			return;

		_dragOverMap = overMap;
		var color = MauiColor.FromArgb(route.Color);
		SetDropHintActive(overMap, color);
		_ = DropZone.FadeToAsync(overMap ? 1 : 0.45, 150);
		_ = LinesPanel.FadeToAsync(overMap ? 0.25 : 0.6, 150);
		_ = ghost.ScaleToAsync(overMap ? 0.85 : 1.05, 200, Easing.SpringOut);
		_ = ghost.RotateToAsync(overMap ? 0 : -2, 200, Easing.CubicOut);
	}

	async Task EndLineDragAsync(bool dropped)
	{
		if (_dragGhost is not { } ghost || _dragRow is not { } row || _dragRoute is not { } route)
			return;
		var onMap = dropped && _dragOverMap;
		_dragRoute = null;
		_dragRow = null;
		_dragGhost = null;
		_dragOverMap = false;

		_ = DropHint.FadeToAsync(0, 150).ContinueWith(_ => Dispatcher.Dispatch(() => DropHint.IsVisible = false));
		_ = DropZone.FadeToAsync(0, 200).ContinueWith(_ => Dispatcher.Dispatch(() => DropZone.IsVisible = false));

		if (onMap)
		{
			// O fantasma é "engolido" pelo mapa e a linha aparece.
			if (_selectedRoute != route)
				SelectRoute(route);
			else
				_ = PopAsync(_routeChipViews.GetValueOrDefault(route) as VisualElement);
			_ = CloseLinesPanelAsync();
			await Task.WhenAll(
				ghost.ScaleToAsync(0.2, 280, Easing.CubicIn),
				ghost.FadeToAsync(0, 280, Easing.CubicIn));
		}
		else
		{
			// Largou no painel: a linha volta ao sítio.
			_ = LinesPanel.FadeToAsync(1, 180);
			await Task.WhenAll(
				ghost.TranslateToAsync(0, 0, 300, Easing.SpringOut),
				ghost.ScaleToAsync(1, 200, Easing.CubicOut),
				ghost.RotateToAsync(0, 200, Easing.CubicOut));
			_ = row.FadeToAsync(1, 120);
			await ghost.FadeToAsync(0, 120);
		}
		DragLayer.Children.Remove(ghost);
	}

	/// <summary>O texto de cima: escuro enquanto não se pode largar, na cor da linha quando se pode.</summary>
	void SetDropHintActive(bool active, MauiColor color)
	{
		DropHint.BackgroundColor = active ? color : MauiColor.FromArgb("#F20F2A42");
		DropHintLabel.TextColor = Theme.Get<MauiColor>(active ? "BtOnAccent" : "BtTextPrimary");
		DropHint.CancelAnimations();
		DropHint.Scale = active ? 1.08 : 1;
		_ = DropHint.ScaleToAsync(1, 220, Easing.SpringOut);
	}

	/// <summary>A cópia da linha que segue o dedo: pintada com a cor da linha, com sombra.</summary>
	static Border CreateDragGhost(BusRoute route, MauiColor color)
	{
		var dark = Theme.Get<MauiColor>("BtOnAccent");
		var grid = new Grid
		{
			ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)],
			ColumnSpacing = 12,
		};
		grid.Add(new Border
		{
			BackgroundColor = MauiColor.FromArgb("#33000000"),
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
			Padding = new Thickness(8, 6),
			MinimumWidthRequest = 52,
			Content = new Label
			{
				Text = route.Number,
				FontFamily = "OpenSansSemibold",
				FontAttributes = FontAttributes.Bold,
				FontSize = 16,
				TextColor = dark,
				HorizontalOptions = LayoutOptions.Center,
			},
		}, 0);
		grid.Add(new Label
		{
			Text = route.Name,
			FontFamily = "OpenSansSemibold",
			FontSize = 14,
			TextColor = dark,
			LineBreakMode = LineBreakMode.TailTruncation,
			VerticalOptions = LayoutOptions.Center,
		}, 1);

		return new Border
		{
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
			StrokeThickness = 0,
			BackgroundColor = color,
			Padding = new Thickness(10),
			Content = grid,
			Shadow = new Shadow { Brush = Brush.Black, Opacity = 0.55f, Radius = 20, Offset = new Point(0, 8) },
		};
	}

	/// <summary>Posição de um elemento dentro da página (contando com o scroll das listas).</summary>
	Point PositionInRoot(VisualElement element)
	{
		double x = 0, y = 0;
		Element? current = element;
		while (current is VisualElement view && view != RootGrid)
		{
			x += view.X + view.TranslationX;
			y += view.Y + view.TranslationY;
			if (view.Parent is ScrollView scroll)
			{
				x -= scroll.ScrollX;
				y -= scroll.ScrollY;
			}
			current = view.Parent;
		}
		return new Point(x, y);
	}
}

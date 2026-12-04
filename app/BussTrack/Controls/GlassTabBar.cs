using BussTrack.Views;
using Microsoft.Maui.Controls.Shapes;

namespace BussTrack.Controls;

/// <summary>
/// Barra de baixo "de vidro": uma cápsula translúcida que flutua por cima do ecrã, com brilho na
/// borda e sombra, e um destaque azul que desliza até ao separador escolhido.
/// Substitui a barra nativa do Shell (escondida em Styles.xaml). Põe-se no fundo de cada página:
/// <c>&lt;controls:GlassTabBar Selected="mapa" /&gt;</c>.
/// </summary>
/// <remarks>
/// É uma imitação do "Liquid Glass" do iOS (o expo-glass-effect é só para Expo/React Native).
/// Não desfoca o que está por trás: o mapa é desenhado numa superfície própria do Android
/// (SurfaceView) que não se consegue desfocar em tempo real sem pesar muito; por isso o vidro
/// é feito com transparência, um degradê e uma borda que brilha em cima.
/// </remarks>
public class GlassTabBar : ContentView
{
	/// <summary>Os separadores, pela ordem em que aparecem. A rota tem de ser igual à do AppShell.xaml.</summary>
	static readonly (string Title, string Icon, string Route)[] Tabs =
	[
		("Início", "tab_home.png", "inicio"),
		("Linhas", "tab_lines.png", "linhas"),
		("Mapa", "tab_map.png", "mapa"),
		("Horários", "tab_schedule.png", "horarios"),
		("Perfil", "tab_profile.png", "perfil"),
	];

	public static readonly BindableProperty SelectedProperty = BindableProperty.Create(
		nameof(Selected), typeof(string), typeof(GlassTabBar), "inicio",
		propertyChanged: (bindable, _, _) => ((GlassTabBar)bindable).UpdateSelection(animated: false));

	/// <summary>A rota do separador desta página (ex.: "mapa").</summary>
	public string Selected
	{
		get => (string)GetValue(SelectedProperty);
		set => SetValue(SelectedProperty, value);
	}

	/// <summary>Altura total que a barra ocupa (cápsula + margem de baixo): as listas deixam este espaço no fim.</summary>
	public const double ReservedHeight = 100;

	const double BarHeight = 68;

	readonly Grid _items = new() { ColumnSpacing = 0 };
	readonly Border _indicator;
	readonly List<(Image Icon, Label Title, View Item)> _views = [];

	public GlassTabBar()
	{
		VerticalOptions = LayoutOptions.End;
		Margin = new Thickness(16, 0, 16, 16);

		var accent = Theme.Get<Color>("BtAccent");

		// Destaque do separador escolhido: uma cápsula azul translúcida que desliza.
		_indicator = new Border
		{
			StrokeThickness = 1,
			Stroke = accent.WithAlpha(0.45f),
			BackgroundColor = accent.WithAlpha(0.18f),
			StrokeShape = new RoundRectangle { CornerRadius = 22 },
			Margin = new Thickness(6, 8),
			HorizontalOptions = LayoutOptions.Fill,
			InputTransparent = true,
		};

		for (var i = 0; i < Tabs.Length; i++)
			_items.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		_items.Add(_indicator, 0);

		for (var i = 0; i < Tabs.Length; i++)
		{
			var (title, icon, route) = Tabs[i];
			var image = new Image { Source = icon, WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center };
			var label = new Label
			{
				Text = title,
				FontSize = 12,
				FontFamily = "OpenSansSemibold",
				HorizontalOptions = LayoutOptions.Center,
			};
			var content = new VerticalStackLayout
			{
				Spacing = 3,
				VerticalOptions = LayoutOptions.Center,
				InputTransparent = true,
				Children = { image, label },
			};
			// A área de toque é a coluna toda (altura da barra), não só o ícone e o texto.
			var item = new Grid { BackgroundColor = Colors.Transparent, Children = { content } };
			SemanticProperties.SetDescription(item, $"{title}, separador {i + 1} de {Tabs.Length}");
			var tap = new TapGestureRecognizer();
			tap.Tapped += async (_, _) => await GoToAsync(route);
			item.GestureRecognizers.Add(tap);

			_items.Add(item, i);
			_views.Add((image, label, item));
		}

		// A cápsula de vidro.
		Content = new Border
		{
			HeightRequest = BarHeight,
			StrokeShape = new RoundRectangle { CornerRadius = BarHeight / 2 },
			StrokeThickness = 1.2,
			// Borda que "apanha a luz" em cima e desaparece em baixo.
			Stroke = new LinearGradientBrush(
				[new GradientStop(Colors.White.WithAlpha(0.38f), 0f), new GradientStop(Colors.White.WithAlpha(0.06f), 1f)],
				new Point(0, 0), new Point(0, 1)),
			// Vidro escuro translúcido: um pouco mais claro em cima, como um reflexo.
			// Quase opaco (95–98%): sem desfoque, mais transparente deixava ler o texto que passa
			// por baixo e misturava-o com os nomes dos separadores. O "vidro" vem do degradê,
			// da borda que brilha em cima, da sombra e de a barra flutuar.
			Background = new LinearGradientBrush(
				[
					new GradientStop(Color.FromArgb("#F22A4B6B"), 0f),
					new GradientStop(Color.FromArgb("#F7132A3C"), 0.45f),
					new GradientStop(Color.FromArgb("#FA0B1B2A"), 1f),
				],
				new Point(0, 0), new Point(0, 1)),
			Shadow = new Shadow { Brush = Colors.Black, Opacity = 0.6f, Radius = 26, Offset = new Point(0, 10) },
			Padding = new Thickness(6, 0),
			Content = _items,
		};

		// O destaque só se pode posicionar depois de se saber a largura dos separadores.
		_items.SizeChanged += (_, _) => UpdateSelection(animated: false);
	}

	int SelectedIndex => Math.Max(0, Array.FindIndex(Tabs, t => t.Route == Selected));

	/// <summary>Pinta o separador escolhido e põe o destaque por baixo dele.</summary>
	void UpdateSelection(bool animated)
	{
		var index = SelectedIndex;
		var accent = Theme.Get<Color>("BtAccent");
		var soft = Theme.Get<Color>("BtTextSoft");
		for (var i = 0; i < _views.Count; i++)
		{
			var selected = i == index;
			_views[i].Title.TextColor = selected ? accent : soft;
			_views[i].Title.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
			_views[i].Icon.Opacity = selected ? 1 : 0.55;
			SemanticProperties.SetHint(_views[i].Item, selected ? "Selecionado" : "");
		}

		var columnWidth = _items.Width > 0 ? _items.Width / Tabs.Length : 0;
		var target = columnWidth * index;
		_indicator.CancelAnimations();
		if (animated)
			_ = _indicator.TranslateToAsync(target, 0, 260, Easing.CubicOut);
		else
			_indicator.TranslationX = target;
	}

	async Task GoToAsync(string route)
	{
		if (route == Selected)
			return;

		// O destaque desliza logo para o novo separador (resposta imediata ao toque)...
		var previous = Selected;
		var index = Array.FindIndex(Tabs, t => t.Route == route);
		var columnWidth = _items.Width / Tabs.Length;
		await _indicator.TranslateToAsync(columnWidth * index, 0, 180, Easing.CubicOut);

		// ...e só depois muda de página. O "//" troca de separador sem empilhar páginas.
		await Shell.Current.GoToAsync("//" + route, animate: false);

		// Volta a pôr o destaque no sítio desta página (para quando se regressar a ela).
		Selected = previous;
		UpdateSelection(animated: false);
	}
}

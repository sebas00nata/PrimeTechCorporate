using BussTrack.Views;
using Microsoft.Maui.Controls.Shapes;

namespace BussTrack.Controls;

/// <summary>
/// Barra de baixo "de vidro": uma cápsula que flutua por cima do ecrã, com brilho na borda,
/// e um destaque azul que desliza até ao separador escolhido.
/// Substitui a barra nativa do Shell (escondida em Styles.xaml). Põe-se no fundo de cada página:
/// <c>&lt;controls:GlassTabBar Selected="mapa" /&gt;</c>.
/// </summary>
/// <remarks>
/// É uma imitação do "Liquid Glass" do iOS (o expo-glass-effect é só para Expo/React Native).
/// Não desfoca o que está por trás: no Android isso pesa muito (e o mapa é uma SurfaceView, que nem
/// se deixa desfocar). Também já não usa <see cref="Shadow"/>: no Android a sombra é uma imagem
/// desfocada feita pelo processador, que custava caro e aparecia cortada. Em vez dela há um
/// degradê por trás da cápsula que esbate o conteúdo que passa por baixo (só cor, quase de graça
/// para a placa gráfica), e a cápsula é opaca para o texto de baixo não se ver através dela.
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
		propertyChanged: (bindable, _, _) => ((GlassTabBar)bindable).UpdateSelection());

	/// <summary>A rota do separador desta página (ex.: "mapa").</summary>
	public string Selected
	{
		get => (string)GetValue(SelectedProperty);
		set => SetValue(SelectedProperty, value);
	}

	/// <summary>Altura total que a barra ocupa (cápsula + margem de baixo): as listas deixam este espaço no fim.</summary>
	public const double ReservedHeight = 100;

	const double BarHeight = 68;
	const double FadeHeight = 128;   // altura do degradê que esbate o conteúdo por trás da barra
	const uint SlideMs = 240;

	/// <summary>
	/// O separador de onde se veio. Cada página tem a sua barra; quando a página nova aparece,
	/// o destaque dela começa aqui e desliza até ao separador novo.
	/// </summary>
	static int s_lastIndex = -1;

	readonly Grid _items = new() { ColumnSpacing = 0 };
	readonly Border _indicator;
	readonly List<(Image Icon, Label Title, View Item)> _views = [];
	Page? _page;
	bool _navigating;

	public GlassTabBar()
	{
		VerticalOptions = LayoutOptions.End;
		// A barra ocupa a largura toda (por causa do degradê), mas só a cápsula recebe toques:
		// o resto deixa passar o toque para a lista ou o mapa que estão por baixo.
		InputTransparent = true;
		CascadeInputTransparent = false;

		var accent = Theme.Get<Color>("BtAccent");
		var page = Theme.Get<Color>("BtBgBottom");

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

		// Degradê por trás da cápsula: o conteúdo que passa por baixo vai desaparecendo na cor do
		// fundo, em vez de ficar cortado à vista entre a barra e o fundo do ecrã.
		var fade = new Border
		{
			StrokeThickness = 0,
			HeightRequest = FadeHeight,
			VerticalOptions = LayoutOptions.End,
			InputTransparent = true,
			Background = new LinearGradientBrush(
				[
					new GradientStop(page.WithAlpha(0f), 0f),
					new GradientStop(page.WithAlpha(0.82f), 0.5f),
					new GradientStop(page.WithAlpha(0.96f), 1f),
				],
				new Point(0, 0), new Point(0, 1)),
		};

		// A cápsula de vidro. Opaca: sem desfoque, qualquer transparência deixava ler o texto
		// que passa por baixo misturado com os nomes dos separadores.
		var capsule = new Border
		{
			HeightRequest = BarHeight,
			VerticalOptions = LayoutOptions.End,
			Margin = new Thickness(16, 0, 16, 16),
			StrokeShape = new RoundRectangle { CornerRadius = BarHeight / 2 },
			StrokeThickness = 1.2,
			// Borda que "apanha a luz" em cima e desaparece em baixo.
			Stroke = new LinearGradientBrush(
				[new GradientStop(Colors.White.WithAlpha(0.38f), 0f), new GradientStop(Colors.White.WithAlpha(0.06f), 1f)],
				new Point(0, 0), new Point(0, 1)),
			// Vidro escuro: um pouco mais claro em cima, como um reflexo.
			Background = new LinearGradientBrush(
				[
					new GradientStop(Color.FromArgb("#FF24425E"), 0f),
					new GradientStop(Color.FromArgb("#FF132A3C"), 0.45f),
					new GradientStop(Color.FromArgb("#FF0D1F2E"), 1f),
				],
				new Point(0, 0), new Point(0, 1)),
			Padding = new Thickness(6, 0),
			Content = _items,
		};

		Content = new Grid { InputTransparent = true, CascadeInputTransparent = false, Children = { fade, capsule } };

		// O destaque só se pode posicionar depois de se saber a largura dos separadores.
		_items.SizeChanged += (_, _) => PlaceIndicator(SelectedIndex);
		Loaded += (_, _) => HookPage();
	}

	int SelectedIndex => Math.Max(0, Array.FindIndex(Tabs, t => t.Route == Selected));

	double ColumnX(int index) => _items.Width > 0 ? _items.Width / Tabs.Length * index : 0;

	/// <summary>Liga a barra ao "aparecer" da sua página, para o destaque deslizar quando se chega a ela.</summary>
	void HookPage()
	{
		if (_page is not null)
			return;
		Element? parent = Parent;
		while (parent is not null and not Page)
			parent = parent.Parent;
		if (parent is not Page page)
			return;
		_page = page;
		_page.Appearing += (_, _) => OnPageAppearing();
		OnPageAppearing(); // a primeira vez a página já apareceu antes de a barra estar ligada
	}

	/// <summary>
	/// Chegou-se a esta página: o destaque começa no separador de onde se veio e desliza até ao desta.
	/// </summary>
	void OnPageAppearing()
	{
		_navigating = false;
		var index = SelectedIndex;
		var from = s_lastIndex;
		s_lastIndex = index;
		UpdateSelection();

		if (from < 0 || from == index || _items.Width <= 0 || Motion.IsReduced)
			return;
		_indicator.TranslationX = ColumnX(from);
		_ = _indicator.TranslateToAsync(ColumnX(index), 0, SlideMs, Easing.CubicOut);
	}

	/// <summary>Pinta o separador escolhido e põe o destaque por baixo dele.</summary>
	void UpdateSelection()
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
		PlaceIndicator(index);
	}

	void PlaceIndicator(int index)
	{
		_indicator.CancelAnimations();
		_indicator.TranslationX = ColumnX(index);
	}

	/// <summary>
	/// Muda logo de separador (sem esperar por animações: o toque responde já).
	/// O "//" troca de separador sem empilhar páginas.
	/// </summary>
	async Task GoToAsync(string route)
	{
		if (route == Selected || _navigating)
			return;
		_navigating = true;
		s_lastIndex = SelectedIndex;
		try
		{
			await Shell.Current.GoToAsync("//" + route, animate: false);
		}
		finally
		{
			_navigating = false;
		}
	}
}

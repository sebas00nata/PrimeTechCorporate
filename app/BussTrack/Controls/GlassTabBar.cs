using BussTrack.Views;
using Microsoft.Maui.Controls.Shapes;

namespace BussTrack.Controls;

/// <summary>
/// Barra de baixo "de vidro": uma cápsula que flutua por cima do ecrã, com brilho na borda,
/// e um destaque azul que desliza até ao separador escolhido.
/// Substitui a barra nativa do Shell (escondida em Styles.xaml). Há uma só, na <see cref="Views.TabHostPage"/>,
/// por cima dos 5 separadores: um toque dispara <see cref="TabTapped"/> e a página troca de separador.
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
	/// <summary>
	/// Os separadores, pela ordem em que aparecem. A rota tem de ser igual à da TabHostPage.
	/// Cada ícone tem duas versões: "tab_x.png" (branca) e "tab_x_on.png" (azul, para o escolhido).
	/// </summary>
	static readonly (string Title, string Icon, string Route)[] Tabs =
	[
		("Início", "tab_home", "inicio"),
		("Autocarros", "tab_lines", "linhas"),
		("Mapa", "tab_map", "mapa"),
		("Horários", "tab_schedule", "horarios"),
		("Perfil", "tab_profile", "perfil"),
	];

	public static readonly BindableProperty SelectedProperty = BindableProperty.Create(
		nameof(Selected), typeof(string), typeof(GlassTabBar), "inicio",
		propertyChanged: (bindable, oldValue, _) => ((GlassTabBar)bindable).OnSelectedChanged(oldValue as string));

	/// <summary>A rota do separador escolhido (ex.: "mapa").</summary>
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

	/// <summary>Tocou-se num separador que não é o atual (o argumento é a rota, ex.: "mapa").</summary>
	public event EventHandler<string>? TabTapped;

	readonly Grid _items = new() { ColumnSpacing = 0 };
	readonly Border _indicator;
	readonly List<(Image Icon, Image SelectedIcon, Label Title, Label BoldTitle, View Item)> _views = [];

	public GlassTabBar()
	{
		VerticalOptions = LayoutOptions.End;
		// A barra ocupa a largura toda (por causa do degradê), mas só a cápsula recebe toques: o degradê
		// é InputTransparent e o resto não tem fundo nem gestos, por isso o toque passa para a lista ou
		// o mapa que estão por baixo. (Não pôr InputTransparent na barra: no Android isso passava para
		// os separadores também e o toque atravessava a cápsula.)

		var accent = Theme.Get<Color>("BtAccent");
		var page = Theme.Get<Color>("BtBgBottom");

		// Destaque do separador escolhido: uma cápsula azul translúcida que desliza.
		_indicator = new Border
		{
			StrokeThickness = 1,
			Stroke = accent.WithAlpha(0.45f),
			BackgroundColor = accent.WithAlpha(0.18f),
			StrokeShape = new RoundRectangle { CornerRadius = 22 },
			Margin = new Thickness(2, 8), // estreito dos lados: "Autocarros" é o nome mais comprido e tem de caber dentro
			HorizontalOptions = LayoutOptions.Fill,
			InputTransparent = true,
		};

		for (var i = 0; i < Tabs.Length; i++)
			_items.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		_items.Add(_indicator, 0);

		for (var i = 0; i < Tabs.Length; i++)
		{
			var (title, icon, route) = Tabs[i];
			// Ícone branco e ícone azul sobrepostos: o escolhido mostra o azul (só muda a opacidade, como o texto).
			var image = new Image { Source = $"{icon}.png", WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center };
			var selectedImage = new Image { Source = $"{icon}_on.png", WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, Opacity = 0 };
			// Dois textos sobrepostos, um normal e um em negrito: o escolhido mostra o negrito.
			// Trocar só a opacidade não muda o tamanho de nada; pôr o texto em negrito mudava a largura
			// dele e obrigava o Android a medir os 5 separadores em cada troca.
			var label = new Label
			{
				Text = title,
				FontSize = 12,
				FontFamily = "OpenSansSemibold",
				HorizontalOptions = LayoutOptions.Center,
			};
			var boldLabel = new Label
			{
				Text = title,
				FontSize = 12,
				FontFamily = "OpenSansSemibold",
				FontAttributes = FontAttributes.Bold,
				HorizontalOptions = LayoutOptions.Center,
				Opacity = 0,
			};
			// O separador já é descrito inteiro ao TalkBack (ver em baixo): os textos não se leem à parte.
			AutomationProperties.SetIsInAccessibleTree(label, false);
			AutomationProperties.SetIsInAccessibleTree(boldLabel, false);
			var content = new VerticalStackLayout
			{
				Spacing = 3,
				VerticalOptions = LayoutOptions.Center,
				InputTransparent = true,
				Children = { new Grid { Children = { image, selectedImage } }, new Grid { Children = { label, boldLabel } } },
			};
			// A área de toque é a coluna toda (altura da barra), não só o ícone e o texto.
			var item = new Grid { BackgroundColor = Colors.Transparent, Children = { content } };
			SemanticProperties.SetDescription(item, $"{title}, separador {i + 1} de {Tabs.Length}");
			var tap = new TapGestureRecognizer();
			tap.Tapped += (_, _) =>
			{
				if (route != Selected)
					TabTapped?.Invoke(this, route);
			};
			item.GestureRecognizers.Add(tap);

			_items.Add(item, i);
			_views.Add((image, selectedImage, label, boldLabel, item));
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

		Content = new Grid { Children = { fade, capsule } };

		// O destaque só se pode posicionar depois de se saber a largura dos separadores.
		_items.SizeChanged += (_, _) => PlaceIndicator(SelectedIndex);
		UpdateSelection();
	}

	int SelectedIndex => IndexOf(Selected);

	static int IndexOf(string? route) => Math.Max(0, Array.FindIndex(Tabs, t => t.Route == route));

	double ColumnX(int index) => _items.Width > 0 ? _items.Width / Tabs.Length * index : 0;

	/// <summary>
	/// Mudou o separador escolhido: pinta-o e o destaque desliza do separador antigo para o novo
	/// (fica logo no sítio se as animações estiverem desligadas ou a barra ainda não tiver largura).
	/// </summary>
	void OnSelectedChanged(string? oldRoute)
	{
		var from = IndexOf(oldRoute);
		var index = SelectedIndex;
		UpdateSelection();

		if (_followingFinger)
		{
			// Veio de um deslize: o destaque já chegou ao sítio com o dedo, não volta a deslizar.
			_followingFinger = false;
			return;
		}
		if (oldRoute is null || from == index || _items.Width <= 0 || Motion.IsReduced)
			return;
		_indicator.TranslationX = ColumnX(from);
		_ = _indicator.TranslateToAsync(ColumnX(index), 0, SlideMs, Easing.CubicOut);
	}

	/// <summary>Pinta o separador escolhido e põe o destaque por baixo dele. Não muda o tamanho de nada.</summary>
	void UpdateSelection()
	{
		var index = SelectedIndex;
		var accent = Theme.Get<Color>("BtAccent");
		var soft = Theme.Get<Color>("BtTextSoft");
		for (var i = 0; i < _views.Count; i++)
		{
			var selected = i == index;
			_views[i].Title.TextColor = soft;
			_views[i].Title.Opacity = selected ? 0 : 1;
			_views[i].BoldTitle.TextColor = accent;
			_views[i].BoldTitle.Opacity = selected ? 1 : 0;
			_views[i].Icon.Opacity = selected ? 0 : 0.7;
			_views[i].SelectedIcon.Opacity = selected ? 1 : 0;
			SemanticProperties.SetHint(_views[i].Item, selected ? "Selecionado" : "");
		}
		PlaceIndicator(index);
	}

	bool _followingFinger;

	/// <summary>
	/// Durante um deslize entre separadores: o destaque fica entre dois separadores (ex.: 1,5 = a meio
	/// entre Autocarros e Mapa). Não muda o separador escolhido nem o tamanho de nada.
	/// </summary>
	public void ShowProgress(double fractionalIndex)
	{
		_followingFinger = true;
		_indicator.CancelAnimations();
		_indicator.TranslationX = _items.Width > 0
			? _items.Width / Tabs.Length * Math.Clamp(fractionalIndex, 0, Tabs.Length - 1)
			: 0;
	}

	/// <summary>O deslize acabou sem trocar: o destaque volta ao separador escolhido.</summary>
	public void EndProgress()
	{
		_followingFinger = false;
		PlaceIndicator(SelectedIndex);
	}

	void PlaceIndicator(int index)
	{
		_indicator.CancelAnimations();
		_indicator.TranslationX = ColumnX(index);
	}
}

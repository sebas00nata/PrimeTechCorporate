using BussTrack.Views;
using Microsoft.Maui.Controls.Shapes;

namespace BussTrack.Controls;

/// <summary>
/// Uma opção de um botão segmentado (ex.: "Dias úteis | Fim de semana"): ícone + texto.
/// A escolhida fica preenchida a azul com o ícone escuro; as outras ficam transparentes com o ícone claro.
/// O ícone dá-se pelo nome base: <c>Icon="ic_sun"</c> usa ic_sun_light.png e ic_sun_dark.png.
/// Em vez do ícone pode levar uma bolinha de cor (<see cref="DotColor"/>), como nos botões das linhas.
/// </summary>
public class IconToggle : ContentView
{
	public static readonly BindableProperty TextProperty = BindableProperty.Create(
		nameof(Text), typeof(string), typeof(IconToggle), "",
		propertyChanged: (b, _, v) => ((IconToggle)b)._label.Text = (string)v);

	public static readonly BindableProperty IconProperty = BindableProperty.Create(
		nameof(Icon), typeof(string), typeof(IconToggle), null,
		propertyChanged: (b, _, _) => ((IconToggle)b).Paint());

	public static readonly BindableProperty IsSelectedProperty = BindableProperty.Create(
		nameof(IsSelected), typeof(bool), typeof(IconToggle), false,
		propertyChanged: (b, _, _) => ((IconToggle)b).Paint());

	public static readonly BindableProperty DotColorProperty = BindableProperty.Create(
		nameof(DotColor), typeof(Color), typeof(IconToggle), null,
		propertyChanged: (b, _, _) => ((IconToggle)b).Paint());

	/// <summary>Cor de quando está escolhido. Por omissão é o azul da app; as linhas usam a sua cor.</summary>
	public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
		nameof(SelectedColor), typeof(Color), typeof(IconToggle), null,
		propertyChanged: (b, _, _) => ((IconToggle)b).Paint());

	/// <summary>
	/// Com contorno quando não está escolhido: para botões soltos (ex.: as linhas), que não estão
	/// dentro de um contentor segmentado que já lhes dá a forma.
	/// </summary>
	public static readonly BindableProperty OutlinedProperty = BindableProperty.Create(
		nameof(Outlined), typeof(bool), typeof(IconToggle), false,
		propertyChanged: (b, _, _) => ((IconToggle)b).Paint());

	public bool Outlined { get => (bool)GetValue(OutlinedProperty); set => SetValue(OutlinedProperty, value); }

	public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
	public string? Icon { get => (string?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
	public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
	public Color? DotColor { get => (Color?)GetValue(DotColorProperty); set => SetValue(DotColorProperty, value); }
	public Color? SelectedColor { get => (Color?)GetValue(SelectedColorProperty); set => SetValue(SelectedColorProperty, value); }

	public event EventHandler? Tapped;

	readonly Border _box;
	readonly Image _icon = new() { WidthRequest = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center };
	// Border e não BoxView: com a placa gráfica ligada o BoxView perdia a cor.
	readonly Border _dot = new()
	{
		WidthRequest = 10,
		HeightRequest = 10,
		StrokeThickness = 0,
		StrokeShape = new Ellipse(),
		VerticalOptions = LayoutOptions.Center,
	};
	readonly Label _label = new()
	{
		FontFamily = "OpenSansSemibold",
		FontAttributes = FontAttributes.Bold,
		FontSize = 14,
		VerticalOptions = LayoutOptions.Center,
		LineBreakMode = LineBreakMode.NoWrap,
	};

	public IconToggle()
	{
		_box = new Border
		{
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 10 },
			Padding = new Thickness(12, 0),
			// 44 de altura dentro do contentor de 4 de margem: a zona de toque fica com os 48 dp do Android.
			MinimumHeightRequest = 44,
			Content = new HorizontalStackLayout
			{
				Spacing = 8,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				Children = { _icon, _dot, _label },
			},
		};
		Content = _box;

		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => Tapped?.Invoke(this, EventArgs.Empty);
		GestureRecognizers.Add(tap);
		PressFeedback.SetIsEnabled(this, true);

		Paint();
	}

	void Paint()
	{
		var selected = IsSelected;
		var fill = SelectedColor ?? Theme.Get<Color>("BtAccent");

		_box.BackgroundColor = selected ? fill : Outlined ? Theme.Get<Color>("BtSurface") : Colors.Transparent;
		_box.Stroke = selected ? fill : Theme.Get<Color>("BtCardBorder");
		_box.StrokeThickness = Outlined ? 1 : 0;
		_box.MinimumHeightRequest = Outlined ? 48 : 44;
		_label.TextColor = Theme.Get<Color>(selected ? "BtOnAccent" : "BtTextLight");

		_icon.IsVisible = Icon is not null;
		if (Icon is not null)
			_icon.Source = $"{Icon}_{(selected ? "dark" : "light")}.png";

		_dot.IsVisible = DotColor is not null;
		if (DotColor is not null)
			_dot.BackgroundColor = selected ? Theme.Get<Color>("BtOnAccent") : DotColor;

		SemanticProperties.SetDescription(this, selected ? $"{Text}, escolhido" : Text);
	}
}

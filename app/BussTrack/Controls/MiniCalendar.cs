using System.Globalization;
using BussTrack.Models;
using BussTrack.Views;
using Microsoft.Maui.Controls.Shapes;

namespace BussTrack.Controls;

/// <summary>
/// Calendário pequeno de um mês, nas cores da app, para escolher o dia da viagem.
/// Começa à segunda-feira (como em Portugal). Os dias que já passaram não se podem escolher;
/// hoje tem um anel azul, o dia escolhido fica preenchido a azul, e os feriados têm um ponto amarelo
/// (nesses dias vale o horário de fim de semana).
/// </summary>
public class MiniCalendar : ContentView
{
	const double CellHeight = 44;
	const double DaySize = 38;
	/// <summary>Até quantos meses para a frente se pode ir.</summary>
	const int MonthsAhead = 12;

	static readonly CultureInfo Portuguese = new("pt-PT");
	static readonly string[] WeekdayNames = ["seg", "ter", "qua", "qui", "sex", "sáb", "dom"];

	public event EventHandler<DateTime>? DateSelected;

	readonly Label _monthLabel = new()
	{
		FontFamily = "OpenSansSemibold",
		FontAttributes = FontAttributes.Bold,
		FontSize = 16,
		HorizontalOptions = LayoutOptions.Center,
		VerticalOptions = LayoutOptions.Center,
	};
	readonly Border _previous;
	readonly Border _next;
	readonly Grid _days = new() { RowSpacing = 0, ColumnSpacing = 0 };
	readonly List<DayCell> _cells = [];

	DateTime _month;
	DateTime _selected = DateTime.Today;

	public MiniCalendar()
	{
		_month = FirstOfMonth(DateTime.Today);
		_monthLabel.TextColor = Theme.Get<Color>("BtTextPrimary");

		_previous = CreateArrow("ic_chevron_left.png", "Mês anterior", () => ChangeMonth(-1));
		_next = CreateArrow("ic_chevron_right.png", "Mês seguinte", () => ChangeMonth(+1));

		var header = new Grid
		{
			ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
			Margin = new Thickness(0, 0, 0, 6),
		};
		header.Add(_previous, 0);
		header.Add(_monthLabel, 1);
		header.Add(_next, 2);

		var weekdays = new Grid { Margin = new Thickness(0, 0, 0, 2) };
		for (var column = 0; column < 7; column++)
		{
			weekdays.ColumnDefinitions.Add(new(GridLength.Star));
			weekdays.Add(new Label
			{
				Text = WeekdayNames[column],
				FontSize = 12,
				FontFamily = "OpenSansSemibold",
				TextColor = Theme.Get<Color>(column >= 5 ? "BtTextSoft" : "BtTextLight"),
				HorizontalTextAlignment = TextAlignment.Center,
			}, column);
		}

		for (var column = 0; column < 7; column++)
			_days.ColumnDefinitions.Add(new(GridLength.Star));
		for (var row = 0; row < 6; row++)
			_days.RowDefinitions.Add(new(CellHeight));
		for (var i = 0; i < 42; i++)
		{
			var cell = new DayCell(i, OnDayTapped);
			_cells.Add(cell);
			_days.Add(cell, i % 7, i / 7);
		}

		// Legenda: o ponto amarelo quer dizer feriado.
		var legend = new HorizontalStackLayout
		{
			Spacing = 8,
			Margin = new Thickness(4, 6, 0, 0),
			Children =
			{
				new Border
				{
					WidthRequest = 6,
					HeightRequest = 6,
					StrokeThickness = 0,
					StrokeShape = new Ellipse(),
					BackgroundColor = Theme.Get<Color>("BtWarning"),
					VerticalOptions = LayoutOptions.Center,
				},
				new Label
				{
					Text = "Feriado: vale o horário de fim de semana",
					FontSize = 12,
					TextColor = Theme.Get<Color>("BtTextSoft"),
					VerticalOptions = LayoutOptions.Center,
				},
			},
		};

		Content = new Border
		{
			BackgroundColor = Theme.Get<Color>("BtSurface"),
			Stroke = Theme.Get<Color>("BtCardBorder"),
			StrokeThickness = 1,
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			Padding = new Thickness(8, 8, 8, 12),
			Content = new VerticalStackLayout { Children = { header, weekdays, _days, legend } },
		};

		Render();
	}

	/// <summary>O dia escolhido. Mudá-lo daqui não lança <see cref="DateSelected"/>.</summary>
	public DateTime SelectedDate
	{
		get => _selected;
		set
		{
			_selected = value.Date;
			_month = FirstOfMonth(_selected);
			Render();
		}
	}

	static DateTime FirstOfMonth(DateTime date) => new(date.Year, date.Month, 1);

	DateTime MinMonth => FirstOfMonth(DateTime.Today);
	DateTime MaxMonth => MinMonth.AddMonths(MonthsAhead);

	async void ChangeMonth(int delta)
	{
		var month = _month.AddMonths(delta);
		if (month < MinMonth || month > MaxMonth)
			return;
		_month = month;

		if (!Motion.IsReduced)
		{
			// Desliza um pouco para o lado do mês para onde se vai, e aparece.
			_days.Opacity = 0;
			_days.TranslationX = 16 * delta;
			Render();
			await Task.WhenAll(
				_days.FadeToAsync(1, 160, Easing.CubicOut),
				_days.TranslateToAsync(0, 0, 200, Easing.CubicOut));
		}
		else
		{
			Render();
		}
	}

	void OnDayTapped(int index)
	{
		var date = DateOf(index);
		if (date is not { } day || day < DateTime.Today)
			return;
		_selected = day;
		Render();
		DateSelected?.Invoke(this, day);
	}

	/// <summary>A data da célula <paramref name="index"/> (0–41), ou null se for de outro mês.</summary>
	DateTime? DateOf(int index)
	{
		// Segunda = 0 … domingo = 6.
		var offset = ((int)_month.DayOfWeek + 6) % 7;
		var day = index - offset + 1;
		return day >= 1 && day <= DateTime.DaysInMonth(_month.Year, _month.Month)
			? _month.AddDays(day - 1)
			: null;
	}

	void Render()
	{
		var name = Portuguese.DateTimeFormat.GetMonthName(_month.Month);
		_monthLabel.Text = $"{char.ToUpper(name[0])}{name[1..]} {_month.Year}";

		SetArrowEnabled(_previous, _month > MinMonth);
		SetArrowEnabled(_next, _month < MaxMonth);

		var today = DateTime.Today;
		var lastRowUsed = 0;
		for (var i = 0; i < _cells.Count; i++)
		{
			var date = DateOf(i);
			_cells[i].Show(date, today, _selected);
			if (date is not null)
				lastRowUsed = i / 7;
		}

		// Meses que só ocupam 5 semanas não deixam uma fila vazia em baixo.
		for (var row = 0; row < 6; row++)
			_days.RowDefinitions[row].Height = row <= lastRowUsed ? new GridLength(CellHeight) : new GridLength(0);
	}

	static Border CreateArrow(string icon, string description, Action onTap)
	{
		var arrow = new Border
		{
			WidthRequest = 44,
			HeightRequest = 44,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 12 },
			BackgroundColor = Colors.Transparent,
			Content = new Image { Source = icon, WidthRequest = 22, HeightRequest = 22 },
		};
		SemanticProperties.SetDescription(arrow, description);
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => onTap();
		arrow.GestureRecognizers.Add(tap);
		return arrow;
	}

	static void SetArrowEnabled(Border arrow, bool enabled)
	{
		arrow.Opacity = enabled ? 1 : 0.3;
		arrow.InputTransparent = !enabled;
	}

	/// <summary>Um dia do calendário: o número dentro de um círculo e, se for feriado, um ponto por baixo.</summary>
	sealed class DayCell : Grid
	{
		readonly Border _circle;
		readonly Label _number;
		readonly Border _holidayDot;

		public DayCell(int index, Action<int> onTapped)
		{
			_number = new Label
			{
				FontSize = 15,
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
			};
			_circle = new Border
			{
				WidthRequest = DaySize,
				HeightRequest = DaySize,
				StrokeShape = new Ellipse(),
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				Content = _number,
			};
			_holidayDot = new Border
			{
				WidthRequest = 5,
				HeightRequest = 5,
				StrokeThickness = 0,
				StrokeShape = new Ellipse(),
				BackgroundColor = Theme.Get<Color>("BtWarning"),
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.End,
				Margin = new Thickness(0, 0, 0, 2),
			};
			Add(_circle);
			Add(_holidayDot);

			var tap = new TapGestureRecognizer();
			tap.Tapped += (_, _) => onTapped(index);
			GestureRecognizers.Add(tap);
		}

		public void Show(DateTime? date, DateTime today, DateTime selected)
		{
			IsVisible = date is not null;
			if (date is not { } day)
				return;

			var isSelected = day == selected;
			var isToday = day == today;
			var isPast = day < today;
			var isHoliday = SchoolCalendar.IsHoliday(day);
			var isWeekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

			_number.Text = day.Day.ToString(CultureInfo.InvariantCulture);
			_number.FontFamily = isSelected || isToday ? "OpenSansSemibold" : "OpenSansRegular";
			_number.FontAttributes = isSelected || isToday ? FontAttributes.Bold : FontAttributes.None;
			_number.TextColor = Theme.Get<Color>(
				isSelected ? "BtOnAccent"
				: isToday ? "BtAccent"
				: isWeekend || isHoliday ? "BtTextSoft"
				: "BtTextPrimary");

			_circle.BackgroundColor = isSelected ? Theme.Get<Color>("BtAccent") : Colors.Transparent;
			_circle.Stroke = Theme.Get<Color>("BtAccent");
			_circle.StrokeThickness = isToday && !isSelected ? 1.5 : 0;

			_holidayDot.IsVisible = isHoliday && !isSelected;
			Opacity = isPast ? 0.3 : 1;
			InputTransparent = isPast;

			var label = day.ToString("dddd, d 'de' MMMM", Portuguese);
			SemanticProperties.SetDescription(this,
				isHoliday ? $"{label}, feriado" : isSelected ? $"{label}, escolhido" : label);
		}
	}
}

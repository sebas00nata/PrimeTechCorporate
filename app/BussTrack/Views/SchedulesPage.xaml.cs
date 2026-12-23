using BussTrack.Models;
using BussTrack.Services;

namespace BussTrack.Views;

public partial class SchedulesPage : TabView
{
	public override string Route => "horarios";
	public override string TabTitle => "Horários";

	readonly IBusDataService _data;
	IReadOnlyList<BusLine> _lines = [];
	BusLine? _selectedLine;
	ServiceDays _selectedDays = TodaysServiceDays();
	SchoolPeriod _selectedPeriod = SchoolCalendar.Today();
	BusCard? _openCard;
	IDispatcherTimer? _clock;

	public SchedulesPage(IBusDataService data)
	{
		InitializeComponent();
		_data = data;
	}

	protected override async Task PrepareAsync()
	{
		_lines = await _data.GetTimetablesAsync();
		_selectedLine = _lines.FirstOrDefault();
		ShowSelection();
	}

	protected override IEnumerable<VisualElement> EntranceViews =>
		[DaysRow, PeriodRow, LinesBar, LineNameLabel, .. BusList.Children.OfType<VisualElement>().Take(5)];

	public override async void OnTabAppearing()
	{
		await EnsurePreparedAsync();
		if (!IsShown)
			return; // entretanto mudou-se de separador

		// De 20 em 20 segundos atualiza o "faltam X min" do autocarro aberto.
		_clock ??= CreateClock();
		_clock.Start();
		// Primeiro a imagem da troca, depois o conteúdo novo (na imagem seguinte).
		Dispatcher.Dispatch(() =>
		{
			if (IsShown)
				_openCard?.Refresh();
		});
	}

	public override void OnTabDisappearing() => _clock?.Stop();

	IDispatcherTimer CreateClock()
	{
		var clock = Dispatcher.CreateTimer();
		clock.Interval = TimeSpan.FromSeconds(20);
		clock.Tick += (_, _) => _openCard?.Refresh();
		return clock;
	}

	// Aos feriados também vale o horário de fim de semana.
	static ServiceDays TodaysServiceDays() => SchoolCalendar.ServiceDaysFor(DateTime.Today);

	void OnWeekdaysTapped(object? sender, TappedEventArgs e) => SelectDays(ServiceDays.Weekdays);
	void OnWeekendsTapped(object? sender, TappedEventArgs e) => SelectDays(ServiceDays.Weekends);

	void SelectDays(ServiceDays days)
	{
		if (days == _selectedDays)
			return;
		_selectedDays = days;
		ShowSelection();
	}

	void OnSchoolTapped(object? sender, TappedEventArgs e) => SelectPeriod(SchoolPeriod.School);
	void OnHolidaysTapped(object? sender, TappedEventArgs e) => SelectPeriod(SchoolPeriod.Holidays);

	void SelectPeriod(SchoolPeriod period)
	{
		if (period == _selectedPeriod)
			return;
		_selectedPeriod = period;
		ShowSelection();
	}

	void SelectLine(BusLine line)
	{
		if (line == _selectedLine)
			return;
		_selectedLine = line;
		ShowSelection();
	}

	/// <summary>Muda sempre que a lista é refeita: um preenchimento antigo que ainda esteja a correr pára.</summary>
	int _listVersion;

	/// <summary>
	/// Pinta os botões escolhidos e mostra os autocarros da linha e dos dias escolhidos.
	/// Os cartões entram em grupos pequenos, com uma pausa entre grupos para o ecrã responder:
	/// criar os 26 de uma vez deixava a app parada mais de um segundo.
	/// </summary>
	async void ShowSelection()
	{
		Paint(WeekdaysButton, WeekdaysLabel, _selectedDays == ServiceDays.Weekdays);
		Paint(WeekendsButton, WeekendsLabel, _selectedDays == ServiceDays.Weekends);
		Paint(SchoolButton, SchoolLabel, _selectedPeriod == SchoolPeriod.School);
		Paint(HolidaysButton, HolidaysLabel, _selectedPeriod == SchoolPeriod.Holidays);
		PeriodRow.IsVisible = _selectedDays == ServiceDays.Weekdays;
		PeriodHint.Text = SchoolCalendar.TimetableHint(_selectedDays, DateTime.Today, _selectedPeriod);
		PeriodHint.IsVisible = PeriodHint.Text is not null;

		LinesBar.Children.Clear();
		foreach (var line in _lines)
			LinesBar.Children.Add(CreateLineChip(line));

		_openCard = null;
		BusList.Children.Clear();
		if (_selectedLine is null)
			return;

		LineNameLabel.Text = $"Linha {_selectedLine.Number} · {_selectedLine.Name}";
		var trips = _selectedLine.Trips.Where(t => t.Days == _selectedDays && t.RunsOn(DateTime.Today, _selectedPeriod)).ToList();
		EmptyLabel.IsVisible = trips.Count == 0;

		const int CardsPerGroup = 4;
		var version = ++_listVersion;
		var runsToday = TodaysServiceDays();
		foreach (var group in trips.Chunk(CardsPerGroup))
		{
			foreach (var trip in group)
				BusList.Children.Add(new BusCard(trip, runsToday: trip.Days == runsToday, OnBusTapped));

			await Task.Delay(16); // uma imagem do ecrã (60 por segundo) para desenhar e responder a toques
			if (version != _listVersion)
				return; // entretanto escolheu-se outra linha ou outro dia
		}
	}

	View CreateLineChip(BusLine line)
	{
		var label = new Label { Text = line.Number, Style = Res<Style>("BtToggleText") };
		var chip = new Border
		{
			Style = Res<Style>("BtToggle"),
			Padding = new Thickness(18, 10),
			Content = label,
		};
		Paint(chip, label, line == _selectedLine);

		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => SelectLine(line);
		chip.GestureRecognizers.Add(tap);
		return chip;
	}

	static void Paint(Border button, Label text, bool selected)
	{
		button.BackgroundColor = Res<Color>(selected ? "BtAccent" : "BtSurface");
		button.Stroke = Res<Color>(selected ? "BtAccent" : "BtCardBorder");
		text.TextColor = Res<Color>(selected ? "BtOnAccent" : "BtTextLight");
	}

	/// <summary>Toca-se num autocarro: fecha o que estava aberto e abre (ou fecha) este.</summary>
	async void OnBusTapped(BusCard card)
	{
		if (_openCard == card)
		{
			_openCard = null;
			await card.CollapseAsync();
			return;
		}

		var previous = _openCard;
		_openCard = card;
		if (previous is not null)
			await previous.CollapseAsync();

		await card.ExpandAsync();
		await Scroller.ScrollToAsync(card, ScrollToPosition.MakeVisible, animated: true);
	}

	static T Res<T>(string key) => Theme.Get<T>(key);

	/// <summary>
	/// Cartão de um autocarro. Fechado mostra o percurso e quando passa em Samora Correia;
	/// aberto mostra quanto falta para a próxima localidade e todas as paragens com as horas.
	/// </summary>
	sealed class BusCard : Border
	{
		// Quanto tempo cada paragem espera pela anterior antes de aparecer (efeito "cascata").
		const int StaggerMs = 45;

		readonly BusTrip _trip;
		readonly bool _runsToday;
		readonly Image _chevron;
		readonly VerticalStackLayout _details = new() { Spacing = 0, IsVisible = false };
		readonly Label _headline = new() { FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold, FontSize = 16 };
		readonly Label _detail = new() { FontSize = 13 };
		readonly List<StopRow> _rows = [];

		public BusCard(BusTrip trip, bool runsToday, Action<BusCard> onTapped)
		{
			_trip = trip;
			_runsToday = runsToday;
			Style = Res<Style>("BtCard");
			_headline.TextColor = Res<Color>("BtAccent");
			_detail.TextColor = Res<Color>("BtTextLight");

			_chevron = new Image
			{
				Source = "ic_chevron_down.png",
				WidthRequest = 20,
				HeightRequest = 20,
				VerticalOptions = LayoutOptions.Center,
			};

			var subtitle = new Label
			{
				Text = $"Passa em {trip.LocalStop.Name}",
				Style = Res<Style>("BtCardSubtitle"),
			};
			var titles = new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Children =
				{
					new Label { Text = trip.Route, Style = Res<Style>("BtCardTitle"), FontSize = 16, MaxLines = 2, LineBreakMode = LineBreakMode.WordWrap },
					subtitle,
				},
			};
			if (trip.Note is not null)
				titles.Children.Add(new Label { Text = trip.Note, FontSize = 12, TextColor = Res<Color>("BtAccent") });

			// A hora a que passa cá fica grande, à direita, como os minutos no ecrã Início.
			var localTime = new Label
			{
				Text = trip.LocalStop.TimeText,
				Style = Res<Style>("BtMinutes"),
				FontSize = 24,
				HorizontalOptions = LayoutOptions.End,
			};

			var header = new Grid
			{
				ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
				ColumnSpacing = 12,
			};
			header.Add(new Border
			{
				Style = Res<Style>("BtLineBadge"),
				Padding = new Thickness(8),
				Content = new Image { Source = "ic_bus_dark.png", WidthRequest = 22, HeightRequest = 22 },
			}, 0);
			header.Add(titles, 1);
			header.Add(localTime, 2);
			header.Add(_chevron, 3);

			Content = new VerticalStackLayout { Children = { header, _details } };

			var tap = new TapGestureRecognizer();
			tap.Tapped += (_, _) => onTapped(this);
			PressFeedback.SetIsEnabled(this, true);
			GestureRecognizers.Add(tap);
		}

		/// <summary>Abre o cartão: primeiro o aviso, depois as paragens, uma a uma, a deslizar para cima.</summary>
		public async Task ExpandAsync()
		{
			_details.Children.Clear();
			_rows.Clear();

			var banner = new Border
			{
				Style = Res<Style>("BtFavCard"),
				Margin = new Thickness(0, 14, 0, 8),
				Padding = new Thickness(14, 10),
				Content = new VerticalStackLayout { Spacing = 2, Children = { _headline, _detail } },
			};
			_details.Children.Add(banner);

			for (var i = 0; i < _trip.Stops.Count; i++)
			{
				var row = new StopRow(_trip.Stops[i], isFirst: i == 0, isLast: i == _trip.Stops.Count - 1);
				_rows.Add(row);
				_details.Children.Add(row);
			}
			Refresh();

			List<VisualElement> items = [banner, .. _rows];
			foreach (var item in items)
			{
				item.CancelAnimations();
				item.Opacity = 0;
				item.TranslationY = 14;
			}
			_details.IsVisible = true;

			await Task.WhenAll(
				_chevron.RotateToAsync(180, 200, Easing.CubicOut),
				Task.WhenAll(items.Select((item, i) => RevealAsync(item, i * StaggerMs))));
		}

		public async Task CollapseAsync()
		{
			foreach (var item in _details.Children.OfType<VisualElement>())
				item.CancelAnimations();

			await Task.WhenAll(
				_chevron.RotateToAsync(0, 200, Easing.CubicOut),
				_details.FadeToAsync(0, 150, Easing.SinIn));
			_details.IsVisible = false;
			_details.Opacity = 1;
			_details.Children.Clear();
			_rows.Clear();
		}

		static async Task RevealAsync(VisualElement item, int delayMs)
		{
			if (delayMs > 0)
				await Motion.Pause(delayMs);
			await Task.WhenAll(
				item.FadeToAsync(1, 220, Easing.SinOut),
				item.TranslateToAsync(0, 0, 260, Easing.CubicOut));
		}

		/// <summary>Atualiza "faltam X min" e as cores das paragens (já passou / próxima / ainda falta).</summary>
		public void Refresh()
		{
			if (_rows.Count == 0)
				return;

			if (!_runsToday)
			{
				_headline.Text = _trip.Days == ServiceDays.Weekdays
					? "Este autocarro só circula de segunda a sexta"
					: "Este autocarro só circula ao fim de semana e feriados";
				_detail.Text = $"Parte de {_trip.First.Name} às {_trip.First.TimeText} e chega a {_trip.Last.Name} às {_trip.Last.TimeText}";
				foreach (var row in _rows)
					row.SetState(StopState.Upcoming);
				return;
			}

			var progress = _trip.GetProgress(DateTime.Now.TimeOfDay);
			_headline.Text = progress.Headline;
			_detail.Text = _trip.Note is null ? progress.Detail : $"{progress.Detail} · {_trip.Note.ToLowerInvariant()}";
			for (var i = 0; i < _rows.Count; i++)
			{
				_rows[i].SetState(
					i < progress.NextStopIndex ? StopState.Passed
					: i == progress.NextStopIndex ? StopState.Next
					: StopState.Upcoming);
			}
		}
	}

	enum StopState { Passed, Next, Upcoming }

	/// <summary>Uma linha do horário: bolinha na linha do tempo, nome da paragem e hora.</summary>
	sealed class StopRow : Grid
	{
		const double RowHeight = 40;

		readonly Border _dot; // Border e não BoxView: com a placa gráfica ligada o BoxView perdia a cor
		readonly Label _name;
		readonly Label _time;

		public StopRow(TripStop stop, bool isFirst, bool isLast)
		{
			HeightRequest = RowHeight;
			ColumnDefinitions = [new(18), new(GridLength.Star), new(GridLength.Auto)];
			ColumnSpacing = 12;

			// Traço vertical a ligar as paragens (começa na primeira e acaba na última).
			var track = new BoxView
			{
				WidthRequest = 2,
				Color = Res<Color>("BtCardBorder"),
				HorizontalOptions = LayoutOptions.Center,
				Margin = new Thickness(0, isFirst ? RowHeight / 2 : 0, 0, isLast ? RowHeight / 2 : 0),
			};
			_dot = new Border
			{
				WidthRequest = 12,
				HeightRequest = 12,
				StrokeThickness = 0,
				StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			};
			_name = new Label { Text = stop.Name, FontSize = 15, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation };
			_time = new Label
			{
				Text = stop.TimeText,
				FontFamily = "OpenSansSemibold",
				FontAttributes = FontAttributes.Bold,
				FontSize = 18,
				VerticalOptions = LayoutOptions.Center,
			};

			this.Add(track, 0);
			this.Add(_dot, 0);
			this.Add(_name, 1);
			this.Add(_time, 2);
		}

		public void SetState(StopState state)
		{
			var passed = state == StopState.Passed;
			var next = state == StopState.Next;

			_dot.BackgroundColor = Res<Color>(next ? "BtAccent" : passed ? "BtCardBorder" : "BtTextSoft");
			_dot.Scale = next ? 1.25 : 1;
			_name.TextColor = Res<Color>(next ? "BtAccent" : passed ? "BtTextSoft" : "BtTextPrimary");
			_name.FontAttributes = next ? FontAttributes.Bold : FontAttributes.None;
			_name.Opacity = passed ? 0.6 : 1;

			// As horas ficam sempre a negrito; as que já passaram só ficam mais claras.
			_time.TextColor = Res<Color>(next ? "BtAccent" : passed ? "BtTextSoft" : "BtTextPrimary");
			_time.FontSize = next ? 20 : 18;
			_time.Opacity = passed ? 0.75 : 1;
		}
	}
}

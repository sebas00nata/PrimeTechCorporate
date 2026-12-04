using System.Globalization;
using BussTrack.Models;
using BussTrack.Services;

namespace BussTrack.Views;

/// <summary>
/// Pesquisa "de onde → para onde", como na app da Ribatejana: as localidades vêm de todas as linhas,
/// e o resultado são todos os autocarros que passam na partida e depois no destino, por ordem de hora.
/// </summary>
public partial class LinesPage : ContentPage
{
	/// <summary>A viagem que aparece quando se abre o ecrã pela primeira vez.</summary>
	const string DefaultFrom = "Samora Correia";
	const string DefaultTo = "Lisboa";

	static readonly StringComparer PortugueseOrder = StringComparer.Create(new CultureInfo("pt-PT"), ignoreCase: true);

	readonly IBusDataService _data;
	IReadOnlyList<BusLine> _lines = [];
	Dictionary<string, Color> _lineColors = [];
	List<string> _towns = [];
	List<string> _destinations = [];
	ServiceDays _selectedDays = TodaysServiceDays();
	SchoolPeriod _selectedPeriod = SchoolCalendar.Today();
	readonly List<JourneyCard> _cards = [];
	JourneyCard? _openCard;
	IDispatcherTimer? _clock;
	bool _showDeparted;

	/// <summary>Enquanto o código muda as listas, os avisos de "mudou a escolha" são ignorados.</summary>
	bool _updatingPickers;

	public LinesPage(IBusDataService data)
	{
		InitializeComponent();
		_data = data;
	}

	string? SelectedFrom => FromPicker.SelectedItem as string;
	string? SelectedTo => ToPicker.SelectedItem as string;

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		if (_lines.Count == 0)
		{
			_lines = await _data.GetTimetablesAsync();
			_lineColors = (await _data.GetRoutesAsync()).ToDictionary(r => r.Number, r => Color.FromArgb(r.Color));

			_towns = _lines
				.SelectMany(line => line.Trips)
				.SelectMany(trip => trip.Stops)
				.Select(stop => stop.Town)
				.Distinct()
				.Order(PortugueseOrder)
				.ToList();

			_updatingPickers = true;
			FromPicker.ItemsSource = _towns;
			FromPicker.SelectedItem = _towns.Contains(DefaultFrom) ? DefaultFrom : null;
			_updatingPickers = false;

			FillDestinations(preferred: DefaultTo);
			PaintDays();
			if (TripRequest.From is null)
				ShowResults();
		}

		// Pedido do Início (ex.: tocou em "Lisboa"): abre já essa viagem, nos dias de hoje.
		if (TripRequest.Take() is { } request && _towns.Contains(request.From))
		{
			_updatingPickers = true;
			FromPicker.SelectedItem = request.From;
			_updatingPickers = false;
			FillDestinations(preferred: request.To);
			_selectedDays = TodaysServiceDays();
			_showDeparted = false;
			PaintDays();
			ShowResults();
			await Scroller.ScrollToAsync(0, 0, false);
		}

		// De 30 em 30 segundos atualiza o "daqui a X min" e qual é o próximo autocarro.
		_clock ??= CreateClock();
		_clock.Start();
		RefreshCards();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_clock?.Stop();
	}

	IDispatcherTimer CreateClock()
	{
		var clock = Dispatcher.CreateTimer();
		clock.Interval = TimeSpan.FromSeconds(30);
		clock.Tick += (_, _) => RefreshCards();
		return clock;
	}

	static ServiceDays TodaysServiceDays() =>
		DateTime.Now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
			? ServiceDays.Weekends
			: ServiceDays.Weekdays;

	// ===== Escolhas =====

	void OnSchoolTapped(object? sender, TappedEventArgs e) => SelectPeriod(SchoolPeriod.School);
	void OnHolidaysTapped(object? sender, TappedEventArgs e) => SelectPeriod(SchoolPeriod.Holidays);

	void SelectPeriod(SchoolPeriod period)
	{
		if (period == _selectedPeriod)
			return;
		_selectedPeriod = period;
		PaintDays();
		ShowResults();
	}

	void OnFromChanged(object? sender, EventArgs e)
	{
		if (_updatingPickers)
			return;
		FillDestinations(preferred: SelectedTo);
		ShowResults();
	}

	void OnToChanged(object? sender, EventArgs e)
	{
		if (!_updatingPickers)
			ShowResults();
	}

	async void OnSwapTapped(object? sender, TappedEventArgs e)
	{
		if (SelectedFrom is not { } from || SelectedTo is not { } to)
			return;

		await SwapButton.RotateToAsync(SwapButton.Rotation + 180, 220, Easing.CubicOut);

		_updatingPickers = true;
		FromPicker.SelectedItem = to;
		_updatingPickers = false;
		FillDestinations(preferred: from);
		ShowResults();
	}

	void OnDepartedToggleTapped(object? sender, TappedEventArgs e)
	{
		_showDeparted = !_showDeparted;
		ShowResults();
	}

	void OnWeekdaysTapped(object? sender, TappedEventArgs e) => SelectDays(ServiceDays.Weekdays);
	void OnWeekendsTapped(object? sender, TappedEventArgs e) => SelectDays(ServiceDays.Weekends);

	void SelectDays(ServiceDays days)
	{
		if (days == _selectedDays)
			return;
		_selectedDays = days;
		PaintDays();
		ShowResults();
	}

	/// <summary>
	/// O destino só mostra as localidades onde se chega a partir da partida escolhida
	/// (num autocarro qualquer, sem mudar de autocarro). Mantém o destino que estava, se ainda der.
	/// </summary>
	void FillDestinations(string? preferred)
	{
		_destinations = SelectedFrom is not { } from
			? []
			: _towns.Where(to => _lines.Any(line => line.Trips.Any(trip => trip.FindJourney(from, to) is not null))).ToList();

		_updatingPickers = true;
		ToPicker.ItemsSource = _destinations;
		ToPicker.SelectedItem = preferred is not null && _destinations.Contains(preferred) ? preferred : null;
		_updatingPickers = false;
	}

	void PaintDays()
	{
		Paint(WeekdaysButton, WeekdaysLabel, _selectedDays == ServiceDays.Weekdays);
		Paint(WeekendsButton, WeekendsLabel, _selectedDays == ServiceDays.Weekends);
		Paint(SchoolButton, SchoolLabel, _selectedPeriod == SchoolPeriod.School);
		Paint(HolidaysButton, HolidaysLabel, _selectedPeriod == SchoolPeriod.Holidays);
		PeriodRow.IsVisible = _selectedDays == ServiceDays.Weekdays;
	}

	static void Paint(Border button, Label text, bool selected)
	{
		button.BackgroundColor = Res<Color>(selected ? "BtAccent" : "BtSurface");
		button.Stroke = Res<Color>(selected ? "BtAccent" : "BtCardBorder");
		text.TextColor = Res<Color>(selected ? "BtOnAccent" : "BtTextLight");
	}

	// ===== Resultado =====

	/// <summary>Muda sempre que a lista é refeita: um preenchimento antigo que ainda esteja a correr pára.</summary>
	int _listVersion;

	/// <summary>
	/// Mostra todos os autocarros (de todas as linhas) que fazem a viagem escolhida nos dias escolhidos.
	/// Os cartões entram em grupos pequenos, para o ecrã não ficar parado a criá-los todos de uma vez.
	/// </summary>
	async void ShowResults()
	{
		var version = ++_listVersion;
		_openCard = null;
		_cards.Clear();
		ResultsList.Children.Clear();

		if (SelectedFrom is not { } from || SelectedTo is not { } to)
		{
			ResultsTitle.Text = "Autocarros";
			EmptyLabel.Text = SelectedFrom is null
				? "Escolhe de onde partes."
				: "Escolhe para onde vais.";
			EmptyLabel.IsVisible = true;
			return;
		}

		var all = _lines
			.SelectMany(line => line.Trips)
			.Where(trip => trip.Days == _selectedDays && trip.RunsIn(_selectedPeriod))
			.Select(trip => trip.FindJourney(from, to))
			.OfType<Journey>()
			.OrderBy(j => j.From.Time)
			.ThenBy(j => j.To.Time)
			.ToList();

		// Hoje começa-se pelo próximo autocarro; os que já partiram só aparecem se se pedir.
		var now = DateTime.Now.TimeOfDay;
		var departed = _selectedDays == TodaysServiceDays() ? all.Count(j => j.From.Time < now) : 0;
		var journeys = _showDeparted ? all : all.Skip(departed).ToList();

		DepartedToggle.IsVisible = departed > 0;
		DepartedToggle.Text = _showDeparted
			? "Esconder os que já partiram"
			: departed == 1 ? "Ver o autocarro que já partiu hoje" : $"Ver os {departed} que já partiram hoje";

		ResultsTitle.Text = all.Count switch
		{
			0 => "Autocarros",
			1 => "1 autocarro",
			_ => $"{all.Count} autocarros",
		};
		EmptyLabel.Text = all.Count == 0
			? _selectedDays == ServiceDays.Weekdays
				? $"Não há autocarros de {from} para {to} de segunda a sexta "
					+ (_selectedPeriod == SchoolPeriod.School ? "no período escolar." : "fora do período escolar.")
				: $"Não há autocarros de {from} para {to} ao fim de semana e feriados."
			: "Já não há mais autocarros hoje.";
		EmptyLabel.IsVisible = journeys.Count == 0;

		const int CardsPerGroup = 4;
		foreach (var group in journeys.Chunk(CardsPerGroup))
		{
			foreach (var journey in group)
			{
				var color = _lineColors.GetValueOrDefault(journey.Trip.LineNumber) ?? Res<Color>("BtAccent");
				var card = new JourneyCard(journey, color, OnCardTapped);
				_cards.Add(card);
				ResultsList.Children.Add(card);
			}
			RefreshCards();

			await Task.Delay(16); // uma imagem do ecrã para desenhar e responder a toques
			if (version != _listVersion)
				return; // entretanto mudou-se a escolha
		}
	}

	/// <summary>
	/// Hoje: os autocarros que já partiram ficam esbatidos e o próximo fica marcado.
	/// Noutro tipo de dia (ex.: ver o fim de semana numa terça) ficam todos normais.
	/// </summary>
	void RefreshCards()
	{
		var isToday = _selectedDays == TodaysServiceDays();
		var now = DateTime.Now.TimeOfDay;
		var next = isToday ? _cards.FirstOrDefault(c => c.Journey.From.Time >= now) : null;

		foreach (var card in _cards)
			card.SetState(isToday ? now : null, isNext: card == next);
	}

	/// <summary>Toca-se num autocarro: fecha o que estava aberto e abre (ou fecha) este.</summary>
	async void OnCardTapped(JourneyCard card)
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
	/// Cartão de um autocarro do resultado. Fechado mostra a linha, a hora de partida e de chegada;
	/// aberto mostra as paragens pelo caminho com as horas.
	/// </summary>
	sealed class JourneyCard : Border
	{
		const int StaggerMs = 40;

		readonly Label _status;
		readonly Image _chevron;
		readonly VerticalStackLayout _details = new() { Spacing = 0, IsVisible = false };

		public Journey Journey { get; }

		public JourneyCard(Journey journey, Color lineColor, Action<JourneyCard> onTapped)
		{
			Journey = journey;
			Style = Res<Style>("BtCard");

			// Número da linha, na cor da linha no mapa.
			var badge = new Border
			{
				Style = Res<Style>("BtLineBadge"),
				BackgroundColor = lineColor,
				MinimumWidthRequest = 54,
				Padding = new Thickness(8, 6),
				Content = new Label { Text = journey.Trip.LineNumber, Style = Res<Style>("BtLineBadgeText") },
			};

			// "06:15 → 07:00" grande. A duração vai na linha de baixo: ao lado das horas, com letra
			// grande (130%), passava para cima do "Daqui a X min".
			var times = new HorizontalStackLayout
			{
				Spacing = 8,
				Children =
				{
					new Label { Text = journey.From.TimeText, Style = Res<Style>("BtMinutes"), FontSize = 22, TextColor = Res<Color>("BtTextPrimary") },
					new Label { Text = "→", FontSize = 18, TextColor = Res<Color>("BtTextSoft"), VerticalOptions = LayoutOptions.Center },
					new Label { Text = journey.To.TimeText, Style = Res<Style>("BtMinutes"), FontSize = 22, TextColor = Res<Color>("BtTextPrimary") },
				},
			};

			var info = new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Children =
				{
					times,
					new Label { Text = $"{journey.DurationText} · {journey.From.Name} → {journey.To.Name}", Style = Res<Style>("BtCardSubtitle"), TextColor = Res<Color>("BtTextLight") },
					new Label { Text = $"Linha {journey.Trip.LineNumber} · {journey.Trip.Route}", Style = Res<Style>("BtCardSubtitle") },
				},
			};
			if (journey.Trip.Note is not null)
				info.Children.Add(new Label { Text = journey.Trip.Note, FontSize = 12, TextColor = Res<Color>("BtAccent") });

			_status = new Label
			{
				FontFamily = "OpenSansSemibold",
				FontAttributes = FontAttributes.Bold,
				FontSize = 12,
				HorizontalOptions = LayoutOptions.End,
				HorizontalTextAlignment = TextAlignment.End,
			};
			_chevron = new Image
			{
				Source = "ic_chevron_down.png",
				WidthRequest = 20,
				HeightRequest = 20,
				HorizontalOptions = LayoutOptions.End,
			};
			var right = new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 4,
				Children = { _status, _chevron },
			};

			var header = new Grid
			{
				ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
				ColumnSpacing = 12,
			};
			header.Add(badge, 0);
			header.Add(info, 1);
			header.Add(right, 2);

			Content = new VerticalStackLayout { Children = { header, _details } };

			var tap = new TapGestureRecognizer();
			tap.Tapped += (_, _) => onTapped(this);
			GestureRecognizers.Add(tap);
		}

		/// <param name="now">Hora de agora, ou null quando o dia escolhido não é hoje.</param>
		public void SetState(TimeSpan? now, bool isNext)
		{
			var departed = now is { } time && Journey.From.Time < time;
			Opacity = departed ? 0.5 : 1;
			Stroke = Res<Color>(isNext ? "BtAccent" : "BtCardBorder");

			if (departed)
			{
				_status.Text = "Já partiu";
				_status.TextColor = Res<Color>("BtTextSoft");
			}
			else if (now is { } t && Journey.From.Time - t is { TotalMinutes: <= 60 } wait)
			{
				var minutes = (int)Math.Ceiling(wait.TotalMinutes);
				_status.Text = minutes <= 1 ? "A partir" : $"Daqui a\n{minutes} min";
				// Amarelo = a partir agora, verde = está quase (até 10 min). O texto diz sempre o mesmo que a cor.
				_status.TextColor = Res<Color>(minutes <= 1 ? "BtWarning" : minutes <= 10 ? "BtSuccess" : "BtAccent");
			}
			else
			{
				_status.Text = isNext ? "Próximo" : "";
				_status.TextColor = Res<Color>("BtAccent");
			}
		}

		/// <summary>Abre o cartão: as paragens aparecem uma a uma, a deslizar para cima.</summary>
		public async Task ExpandAsync()
		{
			_details.Children.Clear();
			var rows = new List<View>();
			for (var i = 0; i < Journey.Stops.Count; i++)
			{
				var row = CreateStopRow(Journey.Stops[i], isFirst: i == 0, isLast: i == Journey.Stops.Count - 1);
				rows.Add(row);
				_details.Children.Add(row);
			}
			_details.Margin = new Thickness(0, 12, 0, 0);

			foreach (var row in rows)
			{
				row.Opacity = 0;
				row.TranslationY = 12;
			}
			_details.IsVisible = true;

			await Task.WhenAll(
				_chevron.RotateToAsync(180, 200, Easing.CubicOut),
				Task.WhenAll(rows.Select((row, i) => RevealAsync(row, i * StaggerMs))));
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
		}

		static async Task RevealAsync(VisualElement item, int delayMs)
		{
			if (delayMs > 0)
				await Motion.Pause(delayMs);
			await Task.WhenAll(
				item.FadeToAsync(1, 220, Easing.SinOut),
				item.TranslateToAsync(0, 0, 260, Easing.CubicOut));
		}

		/// <summary>Uma paragem pelo caminho: bolinha na linha do tempo, nome e hora. Partida e chegada a azul.</summary>
		static Grid CreateStopRow(TripStop stop, bool isFirst, bool isLast)
		{
			const double RowHeight = 38;
			var ends = isFirst || isLast;

			var row = new Grid
			{
				HeightRequest = RowHeight,
				ColumnDefinitions = [new(18), new(GridLength.Star), new(GridLength.Auto)],
				ColumnSpacing = 12,
			};
			// Border e não BoxView: com a placa gráfica ligada o BoxView perdia a cor.
			row.Add(new Border
			{
				WidthRequest = 2,
				StrokeThickness = 0,
				BackgroundColor = Res<Color>("BtCardBorder"),
				HorizontalOptions = LayoutOptions.Center,
				Margin = new Thickness(0, isFirst ? RowHeight / 2 : 0, 0, isLast ? RowHeight / 2 : 0),
			}, 0);
			row.Add(new Border
			{
				WidthRequest = ends ? 13 : 9,
				HeightRequest = ends ? 13 : 9,
				StrokeThickness = 0,
				StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
				BackgroundColor = Res<Color>(ends ? "BtAccent" : "BtTextSoft"),
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			}, 0);
			row.Add(new Label
			{
				Text = stop.Name,
				FontSize = 15,
				FontAttributes = ends ? FontAttributes.Bold : FontAttributes.None,
				TextColor = Res<Color>(ends ? "BtTextPrimary" : "BtTextLight"),
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.TailTruncation,
			}, 1);
			row.Add(new Label
			{
				Text = stop.TimeText,
				FontFamily = "OpenSansSemibold",
				FontAttributes = FontAttributes.Bold,
				FontSize = ends ? 18 : 16,
				TextColor = Res<Color>(ends ? "BtAccent" : "BtTextLight"),
				VerticalOptions = LayoutOptions.Center,
			}, 2);
			return row;
		}
	}
}

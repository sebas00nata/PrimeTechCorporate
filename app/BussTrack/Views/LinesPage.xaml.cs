using System.Globalization;
using BussTrack.Controls;
using BussTrack.Models;
using BussTrack.Services;

namespace BussTrack.Views;

/// <summary>
/// Pesquisa "de onde → para onde", como na app da Ribatejana: as localidades vêm de todas as linhas,
/// e o resultado são todos os autocarros que passam na partida e depois no destino, por ordem de hora.
/// Escolhe-se o dia (mini calendário): o dia decide o horário (dias úteis ou fim de semana/feriado)
/// e dá um palpite para o período escolar, que também se pode mudar à mão.
/// </summary>
public partial class LinesPage : TabView
{
	public override string Route => "linhas";
	public override string TabTitle => "Autocarros";

	/// <summary>A viagem que aparece quando se abre o ecrã pela primeira vez.</summary>
	const string DefaultFrom = "Samora Correia";
	const string DefaultTo = "Lisboa";

	static readonly StringComparer PortugueseOrder = StringComparer.Create(new CultureInfo("pt-PT"), ignoreCase: true);
	static readonly CultureInfo Portuguese = new("pt-PT");

	readonly IBusDataService _data;
	IReadOnlyList<BusLine> _lines = [];
	Dictionary<string, Color> _lineColors = [];
	List<string> _towns = [];
	List<string> _destinations = [];

	/// <summary>O dia da viagem. Decide o horário (<see cref="SelectedDays"/>) e o palpite do período.</summary>
	DateTime _date = DateTime.Today;
	SchoolPeriod _selectedPeriod = SchoolCalendar.Today();
	/// <summary>Só os autocarros desta linha, ou null para todas.</summary>
	string? _lineFilter;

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
	ServiceDays SelectedDays => SchoolCalendar.ServiceDaysFor(_date);
	bool IsToday => _date == DateTime.Today;

	protected override async Task PrepareAsync()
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
		PaintFilters();
		if (TripRequest.From is null)
			ShowResults();
	}

	protected override IEnumerable<VisualElement> EntranceViews =>
		[RouteCard, DateButton, DaysRow, PeriodRow, LineChipsScroller, .. ResultsList.Children.OfType<VisualElement>().Take(3)];

	public override async void OnTabAppearing()
	{
		await EnsurePreparedAsync();
		if (!IsShown)
			return; // entretanto mudou-se de separador

		// De 30 em 30 segundos atualiza o "daqui a X min" e qual é o próximo autocarro.
		_clock ??= CreateClock();
		_clock.Start();

		// Primeiro a imagem da troca, depois o conteúdo novo (na imagem seguinte).
		Dispatcher.Dispatch(async () =>
		{
			if (IsShown)
				await UpdateOnAppearingAsync();
		});
	}

	/// <summary>O que pode ter mudado enquanto se estava noutro separador.</summary>
	async Task UpdateOnAppearingAsync()
	{
		// A app ficou aberta de um dia para o outro: um dia que já passou volta a ser hoje.
		if (_date < DateTime.Today)
			SetDate(DateTime.Today, refresh: false);

		// Pedido do Início (ex.: tocou em "Lisboa"): abre já essa viagem, hoje.
		if (TripRequest.Take() is { } request && _towns.Contains(request.From))
		{
			_updatingPickers = true;
			FromPicker.SelectedItem = request.From;
			_updatingPickers = false;
			FillDestinations(preferred: request.To);
			SetDate(DateTime.Today, refresh: false);
			_showDeparted = false;
			PaintFilters();
			ShowResults();
			await Scroller.ScrollToAsync(0, 0, false);
		}

		await Entrance; // os cartões mudam de opacidade (os que já partiram): só depois de entrarem
		if (IsShown)
			RefreshCards();
	}

	public override void OnTabDisappearing() => _clock?.Stop();

	IDispatcherTimer CreateClock()
	{
		var clock = Dispatcher.CreateTimer();
		clock.Interval = TimeSpan.FromSeconds(30);
		clock.Tick += (_, _) => RefreshCards();
		return clock;
	}

	// ===== Dia da viagem =====

	/// <summary>Muda o dia: o período volta ao palpite do calendário para esse dia.</summary>
	void SetDate(DateTime date, bool refresh = true)
	{
		_date = date.Date;
		_selectedPeriod = SchoolCalendar.For(_date);
		_showDeparted = false;
		Calendar.SelectedDate = _date;
		if (refresh)
		{
			PaintFilters();
			ShowResults();
		}
	}

	async void OnDateButtonTapped(object? sender, TappedEventArgs e)
	{
		if (Calendar.IsVisible)
			await HideCalendarAsync();
		else
			await ShowCalendarAsync();
	}

	async void OnCalendarDateSelected(object? sender, DateTime date)
	{
		SetDate(date);
		await Motion.Pause(120); // deixa ver o dia escolhido a ficar azul antes de fechar
		await HideCalendarAsync();
	}

	async Task ShowCalendarAsync()
	{
		Calendar.SelectedDate = _date;
		Calendar.IsVisible = true;
		if (Motion.IsReduced)
		{
			DateChevron.Rotation = 180;
			return;
		}

		Calendar.Opacity = 0;
		Calendar.TranslationY = -8;
		await Task.WhenAll(
			DateChevron.RotateToAsync(180, 200, Easing.CubicOut),
			Calendar.FadeToAsync(1, 180, Easing.CubicOut),
			Calendar.TranslateToAsync(0, 0, 220, Easing.CubicOut));
	}

	async Task HideCalendarAsync()
	{
		if (!Motion.IsReduced)
		{
			await Task.WhenAll(
				DateChevron.RotateToAsync(0, 200, Easing.CubicOut),
				Calendar.FadeToAsync(0, 140, Easing.SinIn));
		}
		DateChevron.Rotation = 0;
		Calendar.IsVisible = false;
		Calendar.Opacity = 1;
	}

	/// <summary>"Sexta-feira, 4 de dezembro" e por baixo "Hoje · horário de dias úteis".</summary>
	void PaintDate()
	{
		var text = _date.ToString("dddd, d 'de' MMMM", Portuguese);
		DateTitle.Text = char.ToUpper(text[0]) + text[1..];

		var when = IsToday ? "Hoje"
			: _date == DateTime.Today.AddDays(1) ? "Amanhã"
			: null;
		var schedule = SchoolCalendar.IsHoliday(_date) ? "feriado · horário de fim de semana"
			: SelectedDays == ServiceDays.Weekends ? "horário de fim de semana"
			: "horário de dias úteis";
		DateSubtitle.Text = when is null ? char.ToUpper(schedule[0]) + schedule[1..] : $"{when} · {schedule}";
	}

	// Dias úteis / fim de semana: o horário vem do dia, por isso escolher um tipo leva ao próximo dia desse tipo.
	void OnWeekdaysTapped(object? sender, EventArgs e) => JumpTo(ServiceDays.Weekdays);
	void OnWeekendsTapped(object? sender, EventArgs e) => JumpTo(ServiceDays.Weekends);

	void JumpTo(ServiceDays days)
	{
		if (SelectedDays == days)
			return;
		var date = _date;
		while (SchoolCalendar.ServiceDaysFor(date) != days)
			date = date.AddDays(1);
		SetDate(date);
	}

	void OnSchoolTapped(object? sender, EventArgs e) => SelectPeriod(SchoolPeriod.School);
	void OnHolidaysTapped(object? sender, EventArgs e) => SelectPeriod(SchoolPeriod.Holidays);

	void SelectPeriod(SchoolPeriod period)
	{
		if (period == _selectedPeriod)
			return;
		_selectedPeriod = period;
		PaintFilters();
		ShowResults();
	}

	// ===== De onde → para onde =====

	void OnFromChanged(object? sender, EventArgs e)
	{
		if (_updatingPickers)
			return;
		FillDestinations(preferred: SelectedTo);
		ShowResults();
	}

	void OnToChanged(object? sender, EventArgs e)
	{
		if (_updatingPickers)
			return;
		FillLineChips();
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

	void OnTomorrowTapped(object? sender, TappedEventArgs e) => SetDate(DateTime.Today.AddDays(1));

	void OnDepartedToggleTapped(object? sender, TappedEventArgs e)
	{
		_showDeparted = !_showDeparted;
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
		FillLineChips();
	}

	// ===== Linhas =====

	/// <summary>
	/// Um botão por cada linha que faz esta viagem (em qualquer dia), mais "Todas".
	/// Se a linha escolhida já não faz a viagem nova, volta a "Todas".
	/// </summary>
	void FillLineChips()
	{
		var lines = SelectedFrom is { } from && SelectedTo is { } to
			? _lines.Where(line => line.Trips.Any(trip => trip.FindJourney(from, to) is not null)).ToList()
			: [];
		if (_lineFilter is not null && lines.All(line => line.Number != _lineFilter))
			_lineFilter = null;

		LineChips.Children.Clear();
		LineChips.Children.Add(CreateLineChip(null, "Todas"));
		foreach (var line in lines)
			LineChips.Children.Add(CreateLineChip(line.Number, line.Number));
		// Com uma linha só, "Todas" e essa linha mostram o mesmo: não vale a pena escolher.
		LineChipsScroller.IsVisible = lines.Count > 1;
	}

	IconToggle CreateLineChip(string? number, string text)
	{
		var color = number is null ? null : _lineColors.GetValueOrDefault(number);
		var chip = new IconToggle
		{
			Text = text,
			Outlined = true,
			Icon = number is null ? "ic_bus" : null,
			DotColor = number is null ? null : color ?? Res<Color>("BtAccent"),
			SelectedColor = color,
			IsSelected = _lineFilter == number,
			MinimumWidthRequest = 72,
		};
		SemanticProperties.SetDescription(chip, number is null ? "Todas as linhas" : $"Só a linha {number}");
		chip.Tapped += (_, _) =>
		{
			if (_lineFilter == number)
				return;
			_lineFilter = number;
			foreach (var other in LineChips.Children.OfType<IconToggle>())
				other.IsSelected = other == chip;
			ShowResults();
		};
		return chip;
	}

	void PaintFilters()
	{
		PaintDate();
		WeekdaysButton.IsSelected = SelectedDays == ServiceDays.Weekdays;
		WeekendsButton.IsSelected = SelectedDays == ServiceDays.Weekends;
		SchoolButton.IsSelected = _selectedPeriod == SchoolPeriod.School;
		HolidaysButton.IsSelected = _selectedPeriod == SchoolPeriod.Holidays;
		PeriodRow.IsVisible = SelectedDays == ServiceDays.Weekdays;
		PeriodHint.Text = SchoolCalendar.TimetableHint(SelectedDays, _date, _selectedPeriod);
		PeriodHint.IsVisible = PeriodHint.Text is not null;
	}

	// ===== Resultado =====

	/// <summary>Muda sempre que a lista é refeita: um preenchimento antigo que ainda esteja a correr pára.</summary>
	int _listVersion;

	/// <summary>
	/// Mostra todos os autocarros (de todas as linhas, ou da escolhida) que fazem a viagem no dia escolhido.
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
			DepartedToggle.IsVisible = false;
			EmptyLabel.Text = SelectedFrom is null
				? "Escolhe de onde partes."
				: "Escolhe para onde vais.";
			EmptyLabel.IsVisible = true;
			TomorrowButton.IsVisible = false;
			return;
		}

		var days = SelectedDays;
		var all = _lines
			.Where(line => _lineFilter is null || line.Number == _lineFilter)
			.SelectMany(line => line.Trips)
			.Where(trip => trip.Days == days && trip.RunsOn(_date, _selectedPeriod))
			.Select(trip => trip.FindJourney(from, to))
			.OfType<Journey>()
			.OrderBy(j => j.From.Time)
			.ThenBy(j => j.To.Time)
			.ToList();

		// Hoje começa-se pelo próximo autocarro; os que já partiram só aparecem se se pedir.
		var now = DateTime.Now.TimeOfDay;
		var departed = IsToday ? all.Count(j => j.From.Time < now) : 0;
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
		var line = _lineFilter is null ? "" : $" na linha {_lineFilter}";
		EmptyLabel.Text = all.Count == 0
			? $"Não há autocarros de {from} para {to}{line} neste dia"
				+ (days == ServiceDays.Weekdays
					? _selectedPeriod == SchoolPeriod.School ? " (período escolar)." : " (período não escolar)."
					: ".")
			: "Já não há mais autocarros hoje.";
		EmptyLabel.IsVisible = journeys.Count == 0;
		TomorrowButton.IsVisible = IsToday && all.Count > 0 && departed == all.Count && !_showDeparted;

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
	/// Noutro dia ficam todos normais.
	/// </summary>
	void RefreshCards()
	{
		var now = DateTime.Now.TimeOfDay;
		var next = IsToday ? _cards.FirstOrDefault(c => c.Journey.From.Time >= now) : null;

		foreach (var card in _cards)
			card.SetState(IsToday ? now : null, isNext: card == next);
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
					new Image { Source = "ic_arrow_right.png", WidthRequest = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center },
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
			PressFeedback.SetIsEnabled(this, true);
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

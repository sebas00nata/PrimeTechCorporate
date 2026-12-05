using System.Globalization;
using BussTrack.Models;
using BussTrack.Services;
using BussTrack.ViewModels;

namespace BussTrack.Views;

/// <summary>
/// Início: procurar um destino, os próximos autocarros que saem de Samora Correia (com quanto falta)
/// e as linhas favoritas. Os dados vêm dos horários da Ribatejana (os mesmos do Linhas e dos Horários).
/// </summary>
public partial class HomePage : ContentPage
{
	const string HomeTown = TripRequest.HomeTown;
	const int NextCount = 5;            // quantos "próximos autocarros" se mostram
	const int QuickDestinationCount = 6;
	const int SuggestionCount = 5;

	static readonly CompareInfo Compare = new CultureInfo("pt-PT").CompareInfo;
	static readonly StringComparer PortugueseOrder = StringComparer.Create(new CultureInfo("pt-PT"), ignoreCase: true);

	readonly HomeViewModel _viewModel;
	readonly IBusDataService _data;
	IReadOnlyList<BusLine> _lines = [];
	Dictionary<string, Color> _lineColors = [];
	List<string> _destinations = [];
	IDispatcherTimer? _clock;
	bool _firstRender = true;

	public HomePage(HomeViewModel viewModel, IBusDataService data)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_data = data;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		Motion.Refresh();
		_viewModel.Preload();

		if (_lines.Count == 0)
		{
			_lines = await _data.GetTimetablesAsync();
			_lineColors = (await _data.GetRoutesAsync()).ToDictionary(r => r.Number, r => Color.FromArgb(r.Color));
			_destinations = _lines
				.SelectMany(line => line.Trips)
				.SelectMany(trip => trip.Stops.Select(s => s.Town))
				.Distinct()
				.Where(town => town != HomeTown && _lines.Any(l => l.Trips.Any(t => t.FindJourney(HomeTown, town) is not null)))
				.Order(PortugueseOrder)
				.ToList();
			BuildQuickDestinations();
		}

		Refresh();
		_clock ??= CreateClock();
		_clock.Start();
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
		clock.Tick += (_, _) => Refresh();
		return clock;
	}

	void Refresh()
	{
		ShowNextDepartures();
		ShowFavorites();

		if (_firstRender)
		{
			_firstRender = false;
			if (!Motion.IsReduced)
			{
				NextList.Opacity = 0;
				NextList.TranslationY = 8;
				_ = NextList.FadeToAsync(1, 180, Easing.SinOut);
				_ = NextList.TranslateToAsync(0, 0, 220, Easing.CubicOut);
			}
		}
	}

	// ===== Horários =====

	/// <summary>Um autocarro a sair de uma localidade, com o destino final.</summary>
	record Departure(BusTrip Trip, TripStop Stop, string Destination)
	{
		public TimeSpan Time => Stop.Time;
	}

	static ServiceDays DaysOf(DateTime date) =>
		date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? ServiceDays.Weekends : ServiceDays.Weekdays;

	/// <summary>Os autocarros que saem de Samora Correia para outra localidade, num tipo de dia, por ordem de hora.</summary>
	List<Departure> DeparturesOn(DateTime date)
	{
		var days = DaysOf(date);
		var period = SchoolCalendar.For(date);
		var list = new List<Departure>();
		foreach (var trip in _lines.SelectMany(l => l.Trips))
		{
			if (trip.Days != days || !trip.RunsOn(date, period))
				continue;
			var stop = trip.Stops.FirstOrDefault(s => s.Town == HomeTown);
			if (stop is null || trip.Last.Town == HomeTown)
				continue; // não passa cá, ou acaba cá (não é uma "saída")
			list.Add(new Departure(trip, stop, trip.Last.Town));
		}
		return list.OrderBy(d => d.Time).ToList();
	}

	void ShowNextDepartures()
	{
		NextList.Children.Clear();
		var now = DateTime.Now.TimeOfDay;
		var today = DeparturesOn(DateTime.Today);
		var upcoming = today.Where(d => d.Time >= now).ToList();

		if (upcoming.Count > 0)
		{
			NextPlace.Text = $"em {HomeTown}";
			foreach (var departure in upcoming.Take(NextCount))
			{
				// "Último para X": depois deste já não há mais nenhum hoje para o mesmo destino.
				var isLast = !upcoming.Any(d => d.Destination == departure.Destination && d.Time > departure.Time);
				NextList.Children.Add(CreateDepartureCard(departure, now, isLast));
			}
			NextEmpty.IsVisible = false;
			return;
		}

		// Já não há mais hoje: mostra os primeiros de amanhã (só as horas, sem contagem).
		var tomorrow = DeparturesOn(DateTime.Today.AddDays(1));
		NextPlace.Text = "amanhã";
		foreach (var departure in tomorrow.Take(3))
			NextList.Children.Add(CreateDepartureCard(departure, now: null, isLast: false));
		NextEmpty.Text = "Já não há autocarros hoje a sair de Samora Correia. Estes são os primeiros de amanhã.";
		NextEmpty.IsVisible = true;
		NextEmpty.Margin = new Thickness(0, 4, 0, 0);
	}

	/// <param name="now">Hora de agora; null quando o autocarro é de amanhã.</param>
	View CreateDepartureCard(Departure departure, TimeSpan? now, bool isLast)
	{
		var trip = departure.Trip;
		var color = _lineColors.GetValueOrDefault(trip.LineNumber) ?? Theme.Get<Color>("BtAccent");
		var arrival = trip.Last;

		var info = new VerticalStackLayout
		{
			VerticalOptions = LayoutOptions.Center,
			Spacing = 1,
			Children =
			{
				new Label { Text = departure.Destination, Style = Theme.Get<Style>("BtCardTitle"), MaxLines = 2, LineBreakMode = LineBreakMode.WordWrap },
				new Label
				{
					// O nome da paragem só aparece quando não é a principal (ex.: "Samora Correia (Urb. Brejo)").
					Text = departure.Stop.Name is HomeTown or TripRequest.HomeStop
						? $"Chega às {arrival.TimeText} · {DurationText(arrival.Time - departure.Time)}"
						: $"{departure.Stop.Name} · chega às {arrival.TimeText}",
					Style = Theme.Get<Style>("BtCardSubtitle"), MaxLines = 2, LineBreakMode = LineBreakMode.WordWrap,
				},
			},
		};
		if (isLast)
			info.Children.Add(new Label { Text = $"Último para {departure.Destination} hoje", FontSize = 13, FontFamily = "OpenSansSemibold", TextColor = Theme.Get<Color>("BtWarning") });
		else if (trip.Note is not null)
			info.Children.Add(new Label { Text = trip.Note, FontSize = 12, TextColor = Theme.Get<Color>("BtTextSoft") });

		// À direita: quanto falta (grande, com a cor do estado) e a hora (pequena).
		// Nunca só cor: o estado vai sempre escrito.
		string big, small, spoken;
		Color bigColor;
		if (now is { } t)
		{
			var minutes = (int)Math.Ceiling((departure.Time - t).TotalMinutes);
			if (minutes <= 1)
			{
				big = "Agora";
				small = $"às {departure.Stop.TimeText}";
				bigColor = Theme.Get<Color>("BtWarning");
				spoken = "a partir agora";
			}
			else if (minutes < 60)
			{
				big = $"{minutes} min";
				small = $"às {departure.Stop.TimeText}";
				bigColor = Theme.Get<Color>(minutes <= 10 ? "BtSuccess" : "BtAccent");
				spoken = $"daqui a {minutes} minutos";
			}
			else
			{
				big = departure.Stop.TimeText;
				small = minutes % 60 == 0 ? $"daqui a {minutes / 60} h" : $"daqui a {minutes / 60} h {minutes % 60:00}";
				bigColor = Theme.Get<Color>("BtTextPrimary");
				spoken = $"às {departure.Stop.TimeText}";
			}
		}
		else
		{
			big = departure.Stop.TimeText;
			small = "amanhã";
			bigColor = Theme.Get<Color>("BtTextPrimary");
			spoken = $"amanhã às {departure.Stop.TimeText}";
		}

		var right = new VerticalStackLayout
		{
			VerticalOptions = LayoutOptions.Center,
			Spacing = 0,
			Children =
			{
				new Label { Text = big, Style = Theme.Get<Style>("BtMinutes"), FontSize = 22, TextColor = bigColor, HorizontalOptions = LayoutOptions.End },
				new Label { Text = small, Style = Theme.Get<Style>("BtCardSubtitle"), HorizontalOptions = LayoutOptions.End },
			},
		};

		var grid = new Grid
		{
			ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
			ColumnSpacing = 14,
		};
		grid.Add(LineBadge(trip.LineNumber, color), 0);
		grid.Add(info, 1);
		grid.Add(right, 2);

		var card = new Border { Style = Theme.Get<Style>("BtCard"), Content = grid };
		SemanticProperties.SetDescription(card,
			$"Linha {trip.LineNumber} para {departure.Destination}, sai de {departure.Stop.Name} {spoken}, chega às {arrival.TimeText}");
		SemanticProperties.SetHint(card, $"Abre as viagens de {HomeTown} para {departure.Destination}");
		OnTap(card, () => OpenTrip(departure.Destination));
		return card;
	}

	// ===== Linhas favoritas =====

	void ShowFavorites()
	{
		FavoritesList.Children.Clear();
		var favorites = _lines.Where(l => FavoriteLines.Contains(l.Number)).ToList();

		if (favorites.Count == 0)
		{
			var open = new Border
			{
				Style = Theme.Get<Style>("BtToggle"),
				HorizontalOptions = LayoutOptions.Start,
				Margin = new Thickness(0, 12, 0, 0),
				Padding = new Thickness(18, 10),
				Content = new Label { Text = "Abrir o Mapa", Style = Theme.Get<Style>("BtToggleText"), TextColor = Theme.Get<Color>("BtAccent") },
			};
			OnTap(open, () => _ = Shell.Current.GoToAsync("//mapa", false));

			FavoritesList.Children.Add(new Border
			{
				Style = Theme.Get<Style>("BtCard"),
				Content = new VerticalStackLayout
				{
					Children =
					{
						new Label { Text = "Ainda não tens linhas favoritas", Style = Theme.Get<Style>("BtCardTitle") },
						new Label
						{
							Text = "No Mapa, abre o painel Linhas e toca na estrela das linhas que usas. Aparecem aqui com o próximo autocarro.",
							Style = Theme.Get<Style>("BtBody"),
							LineBreakMode = LineBreakMode.WordWrap,
							Margin = new Thickness(0, 4, 0, 0),
						},
						open,
					},
				},
			});
			return;
		}

		var now = DateTime.Now.TimeOfDay;
		var today = DeparturesOn(DateTime.Today);
		foreach (var line in favorites)
		{
			var color = _lineColors.GetValueOrDefault(line.Number) ?? Theme.Get<Color>("BtAccent");
			var next = today.FirstOrDefault(d => d.Trip.LineNumber == line.Number && d.Time >= now);

			var status = next is null
				? new Label { Text = "Sem mais autocarros hoje", Style = Theme.Get<Style>("BtCardSubtitle") }
				: new Label
				{
					Text = $"Próximo às {next.Stop.TimeText} para {next.Destination}",
					Style = Theme.Get<Style>("BtCardSubtitle"),
					TextColor = Theme.Get<Color>("BtTextLight"),
				};

			var grid = new Grid
			{
				ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)],
				ColumnSpacing = 14,
			};
			grid.Add(LineBadge(line.Number, color), 0);
			grid.Add(new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 1,
				Children = { new Label { Text = line.Name, Style = Theme.Get<Style>("BtCardTitle"), FontSize = 16 }, status },
			}, 1);

			var card = new Border { Style = Theme.Get<Style>("BtFavCard"), Content = grid };
			SemanticProperties.SetDescription(card, $"Linha favorita {line.Number}, {line.Name}. {status.Text}");
			if (next is not null)
				OnTap(card, () => OpenTrip(next.Destination));
			FavoritesList.Children.Add(card);
		}
	}

	// ===== Pesquisa e destinos rápidos =====

	/// <summary>Os destinos com mais autocarros hoje a partir de Samora Correia (os mais úteis primeiro).</summary>
	void BuildQuickDestinations()
	{
		QuickDestinations.Children.Clear();
		var popular = DeparturesOn(DateTime.Today)
			.SelectMany(d => d.Trip.Stops.SkipWhile(s => s != d.Stop).Select(s => s.Town).Distinct())
			.Where(town => town != HomeTown)
			.GroupBy(town => town)
			.OrderByDescending(g => g.Count())
			.Take(QuickDestinationCount)
			.Select(g => g.Key);

		foreach (var town in popular)
		{
			var chip = new Border
			{
				Style = Theme.Get<Style>("BtToggle"),
				Padding = new Thickness(16, 10),
				Content = new Label { Text = town, Style = Theme.Get<Style>("BtToggleText"), VerticalOptions = LayoutOptions.Center },
			};
			SemanticProperties.SetDescription(chip, $"Ir para {town}");
			OnTap(chip, () => OpenTrip(town));
			QuickDestinations.Children.Add(chip);
		}
		QuickDestinationsScroller.IsVisible = QuickDestinations.Children.Count > 0;
	}

	void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
	{
		var text = e.NewTextValue?.Trim() ?? "";
		ClearSearchButton.IsVisible = text.Length > 0;
		SuggestionsList.Children.Clear();

		if (text.Length == 0)
		{
			SuggestionsBox.IsVisible = false;
			return;
		}

		var matches = Search(text).Take(SuggestionCount).ToList();
		if (matches.Count == 0)
		{
			SuggestionsList.Children.Add(new Label
			{
				Text = $"Nenhum autocarro de {HomeTown} para \"{text}\".",
				Style = Theme.Get<Style>("BtBody"),
				LineBreakMode = LineBreakMode.WordWrap,
				Padding = new Thickness(16, 12),
			});
		}
		foreach (var town in matches)
			SuggestionsList.Children.Add(CreateSuggestion(town));
		SuggestionsBox.IsVisible = true;
	}

	void OnSearchCompleted(object? sender, EventArgs e)
	{
		if (Search(SearchEntry.Text?.Trim() ?? "").FirstOrDefault() is { } town)
			OpenTrip(town);
	}

	void OnClearSearchTapped(object? sender, TappedEventArgs e)
	{
		SearchEntry.Text = "";
		SearchEntry.Focus();
	}

	/// <summary>
	/// Localidades que contêm o texto, sem ligar a maiúsculas nem acentos ("vila franca" → "Vila Franca de Xira").
	/// As que começam pelo texto vêm primeiro.
	/// </summary>
	IEnumerable<string> Search(string text)
	{
		if (text.Length == 0)
			return [];
		const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
		return _destinations
			.Select(town => (town, at: Compare.IndexOf(town, text, Loose)))
			.Where(x => x.at >= 0)
			.OrderBy(x => x.at == 0 ? 0 : 1)
			.Select(x => x.town);
	}

	View CreateSuggestion(string town)
	{
		var row = new Grid
		{
			ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)],
			ColumnSpacing = 12,
			Padding = new Thickness(16, 0),
			MinimumHeightRequest = 48,
			BackgroundColor = Colors.Transparent,
		};
		row.Add(new Image { Source = "ic_pin.png", WidthRequest = 20, HeightRequest = 20, VerticalOptions = LayoutOptions.Center }, 0);
		row.Add(new Label { Text = town, Style = Theme.Get<Style>("BtBody"), TextColor = Theme.Get<Color>("BtTextPrimary"), VerticalOptions = LayoutOptions.Center }, 1);
		SemanticProperties.SetDescription(row, $"{town}: ver autocarros de {HomeTown} para {town}");
		OnTap(row, () => OpenTrip(town));
		return row;
	}

	// ===== Comum =====

	/// <summary>Abre o ecrã Linhas já com a viagem de Samora Correia para <paramref name="destination"/>.</summary>
	void OpenTrip(string destination)
	{
		SearchEntry.Unfocus();
		TripRequest.Set(HomeTown, destination);
		_ = Shell.Current.GoToAsync("//linhas", false);
	}

	static string DurationText(TimeSpan duration) => duration.TotalMinutes < 60
		? $"{(int)duration.TotalMinutes} min"
		: $"{(int)duration.TotalHours} h {duration.Minutes:00}";

	static Border LineBadge(string number, Color color) => new()
	{
		Style = Theme.Get<Style>("BtLineBadge"),
		BackgroundColor = color,
		MinimumWidthRequest = 54,
		Padding = new Thickness(8, 6),
		Content = new Label { Text = number, Style = Theme.Get<Style>("BtLineBadgeText") },
	};

	/// <summary>Toque com resposta visual curta (escurece e volta), para se perceber que o toque contou.</summary>
	static void OnTap(View view, Action action)
	{
		var tap = new TapGestureRecognizer();
		tap.Tapped += async (_, _) =>
		{
			if (!Motion.IsReduced)
			{
				await view.FadeToAsync(0.6, 60);
				_ = view.FadeToAsync(1, 120);
			}
			action();
		};
		view.GestureRecognizers.Add(tap);
	}
}

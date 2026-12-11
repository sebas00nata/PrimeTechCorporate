using System.Globalization;
using BussTrack.Models;
using BussTrack.Services;
using BussTrack.ViewModels;

namespace BussTrack.Views;

/// <summary>
/// Início: procurar um destino, os próximos autocarros que saem de Samora Correia (com quanto falta)
/// e as linhas favoritas. Os dados vêm dos horários da Ribatejana (os mesmos do Linhas e dos Horários).
/// </summary>
public partial class HomePage : TabView
{
	public override string Route => "inicio";
	public override string TabTitle => "Início";

	const string HomeTown = TripRequest.HomeTown;
	const int NextCount = 3;            // quantas cidades se mostram nos "próximos autocarros" (poucas: o Início fica curto)
	const int LaterCount = 2;           // quantos autocarros seguintes ("Depois às …") por cidade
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
	IDispatcherTimer? _sketchClock;
	bool _firstRender = true;

	/// <summary>Os cartões dos próximos autocarros: reaproveitados (só mudam os textos) em vez de refeitos.</summary>
	readonly List<DepartureCard> _departureCards = [];

	/// <summary>O minuto e a versão das favoritas do que está no ecrã: se nada mudou, não se mexe em nada.</summary>
	DateTime _shownMinute;
	int _shownFavoritesVersion = -1;

	public HomePage(HomeViewModel viewModel, IBusDataService data)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_data = data;
		// "Ver viagem": abre no Linhas a viagem de Samora Correia para o destino do autocarro desenhado.
		OnTap(SeeTripButton, () =>
		{
			if (Sketch.Sketch is { } sketch)
				OpenTrip(sketch.Trip.Last.Town);
		});
	}

	protected override async Task PrepareAsync()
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

	public override async void OnTabAppearing()
	{
		Motion.Refresh();
		_viewModel.Preload();

		await EnsurePreparedAsync();
		if (!IsShown)
			return; // entretanto mudou-se de separador

		_clock ??= CreateClock();
		_clock.Start();
		// Com "reduzir movimento" o autocarro só anda quando muda o minuto (no Refresh).
		if (!Motion.IsReduced)
		{
			_sketchClock ??= CreateSketchClock();
			_sketchClock.Start();
		}
		// Primeiro a imagem da troca, depois o conteúdo novo (na imagem seguinte).
		Dispatcher.Dispatch(() =>
		{
			if (!IsShown)
				return;
			Refresh(); // no mesmo minuto pode não mexer em nada
			if (_selectionDirty)
			{
				_selectionDirty = false;
				ShowSelection();
			}
		});
	}

	public override void OnTabDisappearing()
	{
		_clock?.Stop();
		_sketchClock?.Stop();
		SearchEntry.Unfocus();
		// A escolha não se guarda: ao voltar, a linha mostra outra vez o primeiro.
		if (_selected is not null)
		{
			_selected = null;
			_selectionDirty = true;
		}
	}

	IDispatcherTimer CreateClock()
	{
		var clock = Dispatcher.CreateTimer();
		clock.Interval = TimeSpan.FromSeconds(30);
		clock.Tick += (_, _) => Refresh();
		return clock;
	}

	/// <summary>
	/// Põe em dia os próximos autocarros e as favoritas, mas só se mudou alguma coisa desde a última vez
	/// (o minuto, para o "daqui a X min", ou as favoritas). Voltar ao Início no mesmo minuto não mexe em nada.
	/// </summary>
	void Refresh()
	{
		var now = DateTime.Now;
		var minute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
		if (minute == _shownMinute && FavoriteLines.Version == _shownFavoritesVersion)
			return;
		_shownMinute = minute;
		_shownFavoritesVersion = FavoriteLines.Version;

		ShowNextDepartures();
		ShowFavorites();

		if (_firstRender)
		{
			_firstRender = false;
			if (!Motion.IsReduced)
				_ = AnimateEntranceAsync();
		}
	}

	/// <summary>
	/// A única entrada do Início, na primeira vez: a linha desenhada e depois os cartões sobem e aparecem,
	/// um a seguir ao outro. Só opacidade e deslocação (nada é medido).
	/// </summary>
	async Task AnimateEntranceAsync()
	{
		var views = new List<VisualElement> { Sketch };
		views.AddRange(_departureCards.Select(c => c.View));
		foreach (var view in views)
		{
			view.Opacity = 0;
			view.TranslationY = 12;
		}
		foreach (var view in views)
		{
			_ = view.FadeToAsync(1, 260, Easing.CubicOut);
			_ = view.TranslateToAsync(0, 0, 340, Easing.CubicOut);
			await Task.Delay(45);
		}
	}

	// ===== Horários =====

	/// <summary>Um autocarro a sair de uma localidade, com o destino final.</summary>
	record Departure(BusTrip Trip, TripStop Stop, string Destination)
	{
		public TimeSpan Time => Stop.Time;
	}

	/// <summary>Os autocarros que saem de Samora Correia para outra localidade, num tipo de dia, por ordem de hora.</summary>
	List<Departure> DeparturesOn(DateTime date)
	{
		// Feriados em dia útil usam o horário de fim de semana.
		var days = SchoolCalendar.ServiceDaysFor(date);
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
		var now = DateTime.Now.TimeOfDay;
		var today = DeparturesOn(DateTime.Today);
		var upcoming = today.Where(d => d.Time >= now).ToList();

		if (upcoming.Count > 0)
		{
			NextTitle.Text = "Próximos autocarros";
			// Um cartão por cidade: o próximo autocarro para lá e os dois seguintes.
			var groups = DepartureGroups.ByDestination(upcoming, d => d.Destination, NextCount, LaterCount);
			SetCardCount(groups.Count);
			for (var i = 0; i < groups.Count; i++)
			{
				// "Último para X": depois deste já não há mais nenhum hoje para a mesma cidade.
				var group = groups[i];
				_departureCards[i].Update(group.Next, now, isLast: group.Later.Count == 0, later: group.Later);
			}
			NextEmpty.IsVisible = false;
			_shown = groups.Select(g => g.Next).ToList();
			_shownTomorrow = false;
			ShowSelection();
			return;
		}

		// Já não há mais hoje: mostra os primeiros de amanhã (só as horas, sem contagem).
		var tomorrow = DepartureGroups.ByDestination(DeparturesOn(DateTime.Today.AddDays(1)), d => d.Destination, 3, laterCount: 0)
			.Select(g => g.Next)
			.ToList();
		NextTitle.Text = "Primeiros de amanhã";
		SetCardCount(tomorrow.Count);
		for (var i = 0; i < tomorrow.Count; i++)
			_departureCards[i].Update(tomorrow[i], now: null, isLast: false, later: []);
		NextEmpty.Text = "Já não há autocarros hoje a sair de Samora Correia. Estes são os primeiros de amanhã.";
		NextEmpty.IsVisible = true;
		NextEmpty.Margin = new Thickness(0, 4, 0, 0);
		_shown = tomorrow;
		_shownTomorrow = true;
		ShowSelection();
	}

	// ===== Linha desenhada =====

	/// <summary>Os autocarros dos cartões, pela mesma ordem; e se são os de amanhã.</summary>
	List<Departure> _shown = [];
	bool _shownTomorrow;

	/// <summary>O autocarro escolhido tocando num cartão (null = o primeiro). Não se guarda: ao sair do Início volta a null.</summary>
	Departure? _selected;

	/// <summary>A escolha foi esquecida ao sair do Início e ainda não se voltou a mostrar o primeiro.</summary>
	bool _selectionDirty;

	/// <summary>Põe <paramref name="departure"/> na linha desenhada (toque num cartão).</summary>
	void Select(Departure departure)
	{
		_selected = departure;
		ShowSelection();
	}

	/// <summary>
	/// Mostra na linha o escolhido, ou o primeiro se não há escolha ou se o escolhido já saiu da lista
	/// (passou a hora), e acerta a marca de cada cartão.
	/// </summary>
	void ShowSelection()
	{
		if (_shown.Count == 0)
			return;

		var chosen = _selected is null ? null : _shown.FirstOrDefault(d => d.Trip == _selected.Trip);
		if (chosen is null)
			_selected = null;
		var departure = chosen ?? _shown[0];
		ShowSketch(departure, _shownTomorrow);

		var color = _lineColors.GetValueOrDefault(departure.Trip.LineNumber) ?? Theme.Get<Color>("BtAccent");
		foreach (var card in _departureCards)
			card.SetSelected(card.Departure?.Trip == departure.Trip, color);
	}

	/// <summary>Se o autocarro desenhado é de amanhã (sem contagem, parado na origem).</summary>
	bool _sketchIsTomorrow;

	TimeSpan? SketchNow() => _sketchIsTomorrow ? null : DateTime.Now.TimeOfDay;

	/// <summary>Põe <paramref name="departure"/> na linha desenhada; se já lá está, só a faz andar.</summary>
	void ShowSketch(Departure departure, bool tomorrow)
	{
		_sketchIsTomorrow = tomorrow;
		if (Sketch.Sketch?.Trip == departure.Trip)
		{
			Sketch.Tick(SketchNow());
			return;
		}
		var color = _lineColors.GetValueOrDefault(departure.Trip.LineNumber) ?? Theme.Get<Color>("BtAccent");
		Sketch.Show(LineSketch.Build(departure.Trip, HomeTown), color, SketchNow());
	}

	/// <summary>Faz o autocarro andar a cada 2 s, só com o Início à vista e sem "reduzir movimento".</summary>
	IDispatcherTimer CreateSketchClock()
	{
		var clock = Dispatcher.CreateTimer();
		clock.Interval = TimeSpan.FromSeconds(2);
		clock.Tick += (_, _) =>
		{
			if (Sketch.Sketch is not null)
				Sketch.Tick(SketchNow());
		};
		return clock;
	}

	/// <summary>Deixa exatamente <paramref name="count"/> cartões na lista: reaproveita os que há, cria ou tira o resto.</summary>
	void SetCardCount(int count)
	{
		while (_departureCards.Count < count)
		{
			var card = new DepartureCard(this);
			_departureCards.Add(card);
			NextList.Children.Add(card.View);
		}
		while (_departureCards.Count > count)
		{
			var last = _departureCards[^1];
			_departureCards.RemoveAt(_departureCards.Count - 1);
			NextList.Children.Remove(last.View);
		}
	}

	/// <summary>
	/// Um cartão de "próximo autocarro". Feito uma vez; depois só se mudam os textos e as cores
	/// (<see cref="Update"/>), para voltar ao Início não obrigar a refazer a lista toda.
	/// </summary>
	sealed class DepartureCard
	{
		readonly Border _badge;
		readonly Label _badgeText = new() { Style = Theme.Get<Style>("BtLineBadgeText") };
		readonly Label _title = new() { Style = Theme.Get<Style>("BtCardTitle"), MaxLines = 2, LineBreakMode = LineBreakMode.WordWrap };
		readonly Label _subtitle = new() { Style = Theme.Get<Style>("BtCardSubtitle"), MaxLines = 2, LineBreakMode = LineBreakMode.WordWrap };
		/// <summary>"Último para X hoje" ou a nota do autocarro (escondida se não houver nenhuma).</summary>
		readonly Label _extra = new();
		readonly Label _big = new() { Style = Theme.Get<Style>("BtMinutes"), FontSize = 22, HorizontalOptions = LayoutOptions.End };
		readonly Label _small = new() { Style = Theme.Get<Style>("BtCardSubtitle"), HorizontalOptions = LayoutOptions.End };
		/// <summary>O contorno normal do cartão (o escolhido para a linha desenhada fica com o contorno na cor da linha).</summary>
		static readonly Brush NormalStroke = new SolidColorBrush(Theme.Get<Color>("BtCardBorder"));
		readonly HomePage _owner;
		Departure? _departure;
		string _description = "";
		bool _selected;

		public Border View { get; }
		public Departure? Departure => _departure;

		public DepartureCard(HomePage owner)
		{
			_owner = owner;
			_badge = new Border
			{
				Style = Theme.Get<Style>("BtLineBadge"),
				MinimumWidthRequest = 54,
				Padding = new Thickness(8, 6),
				Content = _badgeText,
			};

			var info = new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 1,
				Children = { _title, _subtitle, _extra },
			};
			// À direita: quanto falta (grande, com a cor do estado) e a hora (pequena).
			var right = new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 0,
				Children = { _big, _small },
			};

			var grid = new Grid
			{
				ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
				ColumnSpacing = 14,
			};
			grid.Add(_badge, 0);
			grid.Add(info, 1);
			grid.Add(right, 2);

			View = new Border { Style = Theme.Get<Style>("BtCard"), Content = grid };
			// Tocar põe este autocarro na linha desenhada; para abrir o Linhas há o "Ver viagem".
			OnTap(View, () =>
			{
				if (_departure is not null)
					_owner.Select(_departure);
			});
		}

		/// <summary>Marca (ou desmarca) o cartão como o que está na linha desenhada. Só muda cores e textos.</summary>
		public void SetSelected(bool selected, Color lineColor)
		{
			_selected = selected;
			// Só muda a cor do contorno (a espessura fica igual): nada é medido outra vez.
			View.Stroke = selected ? new SolidColorBrush(lineColor) : NormalStroke;
			SemanticProperties.SetDescription(View, selected ? _description + ", mostrado na linha" : _description);
		}

		/// <param name="now">Hora de agora; null quando o autocarro é de amanhã.</param>
		/// <param name="later">Os autocarros seguintes de hoje para a mesma cidade ("Depois às …").</param>
		public void Update(Departure departure, TimeSpan? now, bool isLast, IReadOnlyList<Departure> later)
		{
			_departure = departure;
			var trip = departure.Trip;
			var arrival = trip.Last;

			_badge.BackgroundColor = _owner._lineColors.GetValueOrDefault(trip.LineNumber) ?? Theme.Get<Color>("BtAccent");
			_badgeText.Text = trip.LineNumber;
			_title.Text = departure.Destination;
			// O nome da paragem só aparece quando não é a principal (ex.: "Samora Correia (Urb. Brejo)").
			_subtitle.Text = departure.Stop.Name is HomeTown or TripRequest.HomeStop
				? $"Chega às {arrival.TimeText} · {DurationText(arrival.Time - departure.Time)}"
				: $"{departure.Stop.Name} · chega às {arrival.TimeText}";

			// Por baixo: "Último para X hoje" ou "Depois às …" (os seguintes para a mesma cidade).
			// A nota do autocarro ("Só em período escolar") não entra: o Início só mostra os que circulam hoje.
			string? extra = null;
			if (isLast && now is not null)
			{
				extra = $"Último para {departure.Destination} hoje";
				_extra.FontSize = 13;
				_extra.FontFamily = "OpenSansSemibold";
				_extra.TextColor = Theme.Get<Color>("BtWarning");
			}
			else if (DepartureGroups.LaterText(later.Select(d => d.Stop.TimeText).ToList()) is { } laterText)
			{
				extra = laterText;
				_extra.FontSize = 13;
				_extra.FontFamily = "OpenSansRegular";
				_extra.TextColor = Theme.Get<Color>("BtTextLight");
			}
			_extra.Text = extra ?? "";
			_extra.IsVisible = extra is not null;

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
			_big.Text = big;
			_big.TextColor = bigColor;
			_small.Text = small;

			_description = $"Linha {trip.LineNumber} para {departure.Destination}, sai de {departure.Stop.Name} {spoken}, chega às {arrival.TimeText}"
				+ (extra is null ? "" : $". {extra}");
			SemanticProperties.SetDescription(View, _selected ? _description + ", mostrado na linha" : _description);
			SemanticProperties.SetHint(View, "Mostra este autocarro na linha desenhada");
		}
	}

	// ===== Linhas favoritas =====

	void ShowFavorites()
	{
		FavoritesList.Children.Clear();
		var favorites = _lines.Where(l => FavoriteLines.Contains(l.Number)).ToList();

		if (favorites.Count == 0)
		{
			// Sem favoritas: uma só fila (estrela, o que fazer, seta) que leva ao Mapa, onde se marcam.
			var empty = new Grid
			{
				ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
				ColumnSpacing = 14,
			};
			empty.Add(new Image { Source = "ic_star_outline.png", WidthRequest = 22, HeightRequest = 22, VerticalOptions = LayoutOptions.Center }, 0);
			empty.Add(new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 1,
				Children =
				{
					new Label { Text = "Guarda as linhas que usas", Style = Theme.Get<Style>("BtCardTitle"), FontSize = 16 },
					new Label { Text = "Toca na estrela no painel Linhas do Mapa", Style = Theme.Get<Style>("BtCardSubtitle") },
				},
			}, 1);
			empty.Add(Chevron(), 2);

			var emptyCard = new Border { Style = Theme.Get<Style>("BtCard"), Content = empty };
			SemanticProperties.SetDescription(emptyCard, "Ainda não tens linhas favoritas. Toca na estrela das linhas que usas, no painel Linhas do Mapa.");
			SemanticProperties.SetHint(emptyCard, "Abre o Mapa");
			OnTap(emptyCard, () => TabHostPage.Go("mapa"));
			FavoritesList.Children.Add(emptyCard);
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
				ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
				ColumnSpacing = 14,
			};
			grid.Add(LineBadge(line.Number, color), 0);
			grid.Add(new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 1,
				Children = { new Label { Text = line.Name, Style = Theme.Get<Style>("BtCardTitle"), FontSize = 16 }, status },
			}, 1);
			if (next is not null)
				grid.Add(Chevron(), 2);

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
				Padding = new Thickness(12, 10, 16, 10),
				Content = new HorizontalStackLayout
				{
					Spacing = 8,
					Children =
					{
						new Image { Source = "ic_pin.png", WidthRequest = 16, HeightRequest = 16, VerticalOptions = LayoutOptions.Center },
						new Label { Text = town, Style = Theme.Get<Style>("BtToggleText"), FontSize = 14, VerticalOptions = LayoutOptions.Center },
					},
				},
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
		TabHostPage.Go("linhas");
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

	/// <summary>Seta discreta à direita das filas que abrem outro ecrã.</summary>
	static Image Chevron() => new()
	{
		Source = "ic_chevron_right.png",
		WidthRequest = 18,
		HeightRequest = 18,
		Opacity = 0.7,
		VerticalOptions = LayoutOptions.Center,
	};

	/// <summary>
	/// Toque com resposta curta: encolhe um pouco e volta (só transformações, nada é medido),
	/// para se perceber que o toque contou. Com "reduzir movimento", só a ação.
	/// </summary>
	static void OnTap(View view, Action action)
	{
		var tap = new TapGestureRecognizer();
		tap.Tapped += async (_, _) =>
		{
			if (!Motion.IsReduced)
			{
				view.AbortAnimation("ScaleTo");
				await view.ScaleToAsync(0.97, 70, Easing.CubicOut);
				_ = view.ScaleToAsync(1, 220, Easing.CubicOut);
			}
			action();
		};
		view.GestureRecognizers.Add(tap);
	}
}

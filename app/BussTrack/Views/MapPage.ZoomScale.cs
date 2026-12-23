using Mapsui;
using Mapsui.Projections;
using Microsoft.Maui.Controls.Shapes;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace BussTrack.Views;

/// <summary>
/// Zoom do mapa: um só botão redondo com "+". Ao tocar nele (ou ao fazer zoom com dois dedos / duplo
/// toque), o botão cresce e transforma-se num cartão com a escala de zoom: o "+" roda e some, o fundo
/// estica de círculo a cartão e a régua aparece. Na régua há + e − nas pontas, a bolinha do nível atual
/// (que se arrasta) e a distância real em cima (ex.: "200 m"). Parada uns segundos, volta a ser botão.
/// </summary>
public partial class MapPage
{
	const double ButtonSize = 60, CardWidth = 132, CardHeight = 310, CardRadius = 22;
	const uint MorphInMs = 420;     // botão → escala (o momento principal: cresce com um pequeno ressalto)
	const uint MorphOutMs = 280;    // escala → botão (mais rápido do que a entrada)
	const int ScaleLingerMs = 3000; // fica aberta este tempo depois do último toque ou zoom
	const long ScaleTapMs = 320;    // tocar na régua: o mapa desliza até esse nível
	const long ScaleStepMs = 260;   // tocar no + ou no −
	const long ScaleSnapMs = 220;   // largar perto de um nível com nome: encaixa nele
	const double ScaleSnapDistance = 0.3;
	const string MorphAnimation = "zoomTransforma";
	const string ThumbAnimation = "escalaBolinha";

	/// <summary>Níveis com nome na régua (zoom, nome).</summary>
	static readonly (double Zoom, string Name)[] ScaleLevels =
	[
		(18, "Rua"), (16, "Bairro"), (14, "Vila"), (11.5, "Concelho"), (9.5, "Região"),
	];

	/// <summary>Chega ao fim, passa um nadinha (≈4 %) e assenta: dá vida ao crescer sem parecer uma mola.</summary>
	static readonly Easing GentleBack = new(t =>
	{
		const double c1 = 0.9, c3 = c1 + 1;
		var u = t - 1;
		return 1 + c3 * u * u * u + c1 * u * u;
	});

	enum ScaleTouch { None, Slider, Plus, Minus }

	readonly ZoomScaleDrawable _scaleDrawable = new();
	readonly ZoomMorphDrawable _morphDrawable = new();
	readonly List<Label> _scaleLabels = [];
	readonly bool[] _scaleLabelLit = new bool[ScaleLevels.Length];
	double _morph;                // 0 = botão, 1 = escala aberta
	bool _scaleWanted;            // a abrir ou aberta
	int _scaleHideToken;          // cada toque ou zoom adia o fechar
	ScaleTouch _scaleTouch;       // onde está o dedo
	bool _scaleDragged;           // o dedo já arrastou na régua (não foi só um toque)
	PointF _scaleTouchStart;
	int _scaleDetent = -1;        // último nível com nome passado a arrastar (para a vibração)
	double _lastResolution;
	long _scaleQuietUntil;        // movimentos da câmara feitos pela app não abrem a escala

	/// <summary>Chamado no construtor, depois de o mapa existir.</summary>
	void SetUpZoomScale(Mapsui.Map map)
	{
		ZoomButtonIcon.Drawable = new ZoomButtonDrawable();
		ZoomScaleCanvas.Drawable = _scaleDrawable;
		ZoomMorph.Drawable = _morphDrawable;
		foreach (var (_, name) in ScaleLevels)
		{
			var label = new Label
			{
				Text = name,
				FontSize = 13,
				FontFamily = "OpenSansSemibold",
				HorizontalTextAlignment = TextAlignment.End,
				VerticalTextAlignment = TextAlignment.Center,
				TextColor = Theme.Get<MauiColor>("BtTextLight"),
			};
			AbsoluteLayout.SetLayoutBounds(label, new Rect(ZoomScaleDrawable.LabelLeft, 0, ZoomScaleDrawable.LabelWidth, 20));
			_scaleLabels.Add(label);
			ZoomScaleLabels.Children.Add(label);
		}

		_lastResolution = map.Navigator.Viewport.Resolution;
		map.Navigator.ViewportChanged += OnViewportChanged;
		QuietCamera(CameraMs); // a vista inicial não conta como zoom
	}

	/// <summary>Os movimentos da câmara feitos pela app (escolher rota, ir à paragem) não abrem a escala.</summary>
	void QuietCamera(long ms) => _scaleQuietUntil = Environment.TickCount64 + ms + 120;

	void OnViewportChanged(object? sender, EventArgs e)
	{
		if (!MainThread.IsMainThread)
		{
			MainThread.BeginInvokeOnMainThread(() => OnViewportChanged(sender, e));
			return;
		}

		_mapMovingUntil = Environment.TickCount64 + 120; // o mapa está a mexer: o pulsar não pede desenhos (ver StartPulse)
		var resolution = MapView.Map.Navigator.Viewport.Resolution;
		if (Math.Abs(resolution - _lastResolution) < resolution * 1e-5)
			return; // só arrastou o mapa: o zoom é o mesmo
		_lastResolution = resolution;

		UpdateZoomScale();
		if (_scaleWanted)
			ScheduleZoomScaleHide(); // enquanto o zoom mexe, a escala não fecha
		else if (Environment.TickCount64 > _scaleQuietUntil && !LinesPanel.IsVisible)
			ShowZoomScale(); // zoom com os dedos: o botão abre-se sozinho
	}

	// ===== Contas =====

	static double ZoomForResolution(double resolution) => Math.Log2(156543.03392804097 / resolution);

	/// <summary>O zoom mais afastado permitido agora (muda com a rota escolhida).</summary>
	double CurrentMinZoom()
	{
		var bounds = MapView.Map.Navigator.OverrideZoomBounds;
		return bounds is null ? SamoraMinZoom : ZoomForResolution(bounds.Max);
	}

	double CurrentZoom() => ZoomForResolution(MapView.Map.Navigator.Viewport.Resolution);

	/// <summary>Põe a régua, os nomes, o + / − e a distância de acordo com o zoom atual.</summary>
	void UpdateZoomScale()
	{
		var viewport = MapView.Map.Navigator.Viewport;
		var drawable = _scaleDrawable;
		drawable.MinZoom = CurrentMinZoom();
		drawable.MaxZoom = MaxZoom;
		var zoom = ZoomForResolution(viewport.Resolution);
		drawable.Zoom = Math.Clamp(zoom, drawable.MinZoom, drawable.MaxZoom);
		drawable.CanZoomIn = zoom < MaxZoom - 0.02;
		drawable.CanZoomOut = zoom > drawable.MinZoom + 0.02;

		// Escala do mapa: a maior distância "redonda" (1, 2 ou 5 × 10ⁿ metros) que cabe na barra.
		var (_, latitude) = SphericalMercator.ToLonLat(viewport.CenterX, viewport.CenterY);
		var metersPerPoint = viewport.Resolution * Math.Cos(latitude * Math.PI / 180);
		var meters = NiceDistance(metersPerPoint * ZoomScaleDrawable.BarMaxWidth);
		drawable.BarWidth = (float)(meters / metersPerPoint);
		ZoomScaleDistance.Text = meters >= 1000 ? $"{meters / 1000:0.#} km" : $"{meters:0} m";

		// Os nomes dos níveis: o mais perto da bolinha acende, os outros ficam mais apagados.
		for (var i = 0; i < ScaleLevels.Length; i++)
		{
			var label = _scaleLabels[i];
			var level = ScaleLevels[i].Zoom;
			var inRange = level >= drawable.MinZoom - 0.01 && level <= drawable.MaxZoom;
			label.IsVisible = inRange;
			if (!inRange)
				continue;
			label.TranslationY = drawable.YFor(level) - 10;
			var near = Math.Clamp(1 - Math.Abs(drawable.Zoom - level) / 1.2, 0, 1);
			label.Opacity = 0.7 + 0.3 * near; // apagados mas legíveis (contraste ≥ 4,5:1)
			var lit = near > 0.5;
			if (lit != _scaleLabelLit[i])
			{
				_scaleLabelLit[i] = lit;
				label.TextColor = Theme.Get<MauiColor>(lit ? "BtTextPrimary" : "BtTextLight");
			}
		}

		ZoomScaleCanvas.Invalidate();
	}

	static double NiceDistance(double maxMeters)
	{
		var power = Math.Pow(10, Math.Floor(Math.Log10(maxMeters)));
		foreach (var step in new[] { 5, 2, 1 })
		{
			if (step * power <= maxMeters)
				return step * power;
		}
		return power;
	}

	// ===== Botão ↔ escala =====

	void OnZoomButtonTapped(object? sender, TappedEventArgs e)
	{
		if (_scaleWanted)
			return; // já aberta: os toques são da régua
		Tick();
		ShowZoomScale();
	}

	void ShowZoomScale()
	{
		ScheduleZoomScaleHide();
		if (_scaleWanted)
			return;
		_scaleWanted = true;

		UpdateZoomScale();
		ZoomScale.IsVisible = true;
		ZoomScale.InputTransparent = false;
		this.AbortAnimation(MorphAnimation);
		var from = _morph;
		new Animation(SetMorph, from, 1)
			.Commit(this, MorphAnimation, 16, Math.Max(1, (uint)(MorphInMs * (1 - from))), GentleBack);
	}

	void HideZoomScale(bool instantly = false)
	{
		_scaleHideToken++;
		if (!_scaleWanted && _morph < 0.001)
			return;
		_scaleWanted = false;
		_scaleTouch = ScaleTouch.None;
		ZoomScale.InputTransparent = true;
		this.AbortAnimation(MorphAnimation);
		if (instantly)
		{
			SetMorph(0);
			ZoomScale.IsVisible = false;
			return;
		}
		new Animation(SetMorph, Math.Min(_morph, 1), 0)
			.Commit(this, MorphAnimation, 16, Math.Max(1, (uint)(MorphOutMs * Math.Min(_morph, 1))), Easing.CubicInOut,
				(_, cancelled) =>
				{
					if (!cancelled && !_scaleWanted)
						ZoomScale.IsVisible = false;
				});
	}

	/// <summary>
	/// 0 → 1: o fundo estica de círculo (60×60) a cartão, a partir do sítio do botão. No início o "+"
	/// roda um quarto de volta, encolhe e some; a meio a régua aparece por cima do fundo já crescido.
	/// (Pode passar um pouco de 1 no ressalto.) Nada muda de tamanho: o fundo é só redesenhado
	/// (ver <see cref="ZoomMorphDrawable"/>), e o "+" e a régua só mudam de transformação e opacidade.
	/// </summary>
	void SetMorph(double value)
	{
		_morph = value;
		var p = Math.Clamp(value, 0, 1);
		_morphDrawable.Morph = value;
		ZoomMorph.Invalidate();

		var iconGone = Math.Clamp(p / 0.35, 0, 1);
		ZoomButtonIcon.Opacity = 1 - iconGone;
		ZoomButtonIcon.Rotation = 90 * p;
		ZoomButtonIcon.Scale = 1 - 0.4 * iconGone;

		// A régua aparece recortada pela forma do fundo (ver ClipScaleToMorph): o cartão a crescer é que a revela.
		ZoomScale.Opacity = Math.Clamp((p - 0.3) / 0.5, 0, 1);
		ClipScaleToMorph(value);
	}

	/// <summary>
	/// Recorta a régua à forma do fundo neste ponto da animação, para nada da régua ficar de fora
	/// enquanto o fundo cresce ou encolhe. (Com a régua invisível não vale a pena recortar.)
	/// </summary>
	void ClipScaleToMorph(double morph)
	{
		if (ZoomScale.Opacity <= 0)
			return;
		var (width, height, radius) = ZoomMorphDrawable.ShapeFor(morph);
		if (width >= CardWidth - 0.5 && height >= CardHeight - 0.5)
		{
			ZoomScale.Clip = null; // aberta: não é preciso recortar
			return;
		}
		ZoomScale.Clip = new RoundRectangleGeometry(new CornerRadius(radius),
			new Rect(CardWidth - width, (CardHeight - height) / 2, width, height));
	}

	void ScheduleZoomScaleHide()
	{
		var token = ++_scaleHideToken;
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(ScaleLingerMs), () =>
		{
			if (token == _scaleHideToken && _scaleTouch == ScaleTouch.None)
				HideZoomScale();
		});
	}

	// ===== Tocar e arrastar na escala =====

	void OnScaleTouchDown(object? sender, TouchEventArgs e)
	{
		if (e.Touches.Length == 0 || !_scaleWanted)
			return;
		var point = e.Touches[0];
		var drawable = _scaleDrawable;
		ScheduleZoomScaleHide();

		// Pontas da régua: + (aproximar) em cima, − (afastar) em baixo.
		if (point.Y < ZoomScaleDrawable.TrackTop - 14)
		{
			_scaleTouch = ScaleTouch.Plus;
			drawable.PlusPressed = true;
			ZoomScaleCanvas.Invalidate();
			if (drawable.CanZoomIn)
				ZoomMapTo(CurrentZoom() + 1, ScaleStepMs);
			return;
		}
		if (point.Y > drawable.Bottom + 14)
		{
			_scaleTouch = ScaleTouch.Minus;
			drawable.MinusPressed = true;
			ZoomScaleCanvas.Invalidate();
			if (drawable.CanZoomOut)
				ZoomMapTo(CurrentZoom() - 1, ScaleStepMs);
			return;
		}

		_scaleTouch = ScaleTouch.Slider;
		_scaleDragged = false;
		_scaleTouchStart = point;
		_scaleDetent = DetentIndex(CurrentZoom());
		AnimateThumbPress(1);
		ZoomMapTo(drawable.ZoomFor(point.Y), ScaleTapMs);
	}

	void OnScaleDragged(object? sender, TouchEventArgs e)
	{
		if (_scaleTouch != ScaleTouch.Slider || e.Touches.Length == 0)
			return;
		var point = e.Touches[0];
		if (!_scaleDragged && Math.Abs(point.Y - _scaleTouchStart.Y) < 4)
			return; // ainda é um toque
		_scaleDragged = true;

		var zoom = _scaleDrawable.ZoomFor(point.Y);
		ZoomMapTo(zoom, 0); // a arrastar, o mapa segue o dedo sem atraso

		// Passar por um nível com nome dá um toque leve no telemóvel, como um entalhe.
		var detent = DetentIndex(zoom);
		if (detent != _scaleDetent)
		{
			_scaleDetent = detent;
			Tick();
		}
	}

	void OnScaleTouchUp(object? sender, TouchEventArgs e) => EndScaleTouch();

	void OnScaleTouchCancelled(object? sender, EventArgs e) => EndScaleTouch();

	void EndScaleTouch()
	{
		var touch = _scaleTouch;
		_scaleTouch = ScaleTouch.None;
		_scaleDrawable.PlusPressed = _scaleDrawable.MinusPressed = false;
		ZoomScaleCanvas.Invalidate();
		if (touch == ScaleTouch.None)
			return;

		if (touch == ScaleTouch.Slider)
		{
			AnimateThumbPress(0);
			// Largou perto de um nível com nome: encaixa nele.
			if (_scaleDragged)
			{
				var zoom = CurrentZoom();
				var nearest = ScaleLevels.MinBy(level => Math.Abs(level.Zoom - zoom));
				if (Math.Abs(nearest.Zoom - zoom) < ScaleSnapDistance
					&& nearest.Zoom >= _scaleDrawable.MinZoom && nearest.Zoom <= _scaleDrawable.MaxZoom)
					ZoomMapTo(nearest.Zoom, ScaleSnapMs);
			}
		}
		ScheduleZoomScaleHide();
	}

	/// <summary>Quantos níveis com nome ficam abaixo deste zoom.</summary>
	static int DetentIndex(double zoom) => ScaleLevels.Count(level => zoom >= level.Zoom);

	/// <summary>Zoom pela escala. Com uma rota escolhida, faz zoom em cima da linha (nunca a perde de vista).</summary>
	void ZoomMapTo(double zoom, long ms)
	{
		var navigator = MapView.Map.Navigator;
		var viewport = navigator.Viewport;
		var center = new MPoint(viewport.CenterX, viewport.CenterY);
		if (_corridor is not null)
		{
			var (x, y) = _corridor.NearestPointOnPath(center.X, center.Y);
			center = new MPoint(x, y);
		}
		zoom = Math.Clamp(zoom, CurrentMinZoom(), MaxZoom);
		navigator.CenterOnAndZoomTo(center, ResolutionForZoom(zoom), ms, Mapsui.Animations.Easing.CubicOut);
	}

	/// <summary>A bolinha cresce enquanto o dedo está na régua.</summary>
	void AnimateThumbPress(float to)
	{
		this.AbortAnimation(ThumbAnimation);
		new Animation(v =>
		{
			_scaleDrawable.Press = (float)v;
			ZoomScaleCanvas.Invalidate();
		}, _scaleDrawable.Press, to)
			.Commit(this, ThumbAnimation, 16, to > 0 ? 140u : 200u, to > 0 ? Easing.CubicOut : Easing.SpringOut);
	}

	/// <summary>Vibração muito curta (não precisa de autorização nenhuma).</summary>
	static void Tick()
	{
#if ANDROID
		Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView?
			.PerformHapticFeedback(Android.Views.FeedbackConstants.ClockTick);
#endif
	}

	// ===== Desenhos =====

	/// <summary>
	/// O fundo do zoom (o cartão escuro com a sombra), do círculo do botão (60×60) ao cartão da escala
	/// (132×310), encostado à direita e centrado na vertical. Desenha-se numa área fixa, com
	/// <see cref="Pad"/> de folga à volta para a sombra; a mesma aparência do antigo Border com o estilo
	/// BtCard (fundo BtSurface, borda BtCardBorder de 1) e a sombra preta (0,5; raio 16; desvio 0,5).
	/// </summary>
	sealed class ZoomMorphDrawable : IDrawable
	{
		public const float Pad = 24;

		/// <summary>0 = botão, 1 = cartão (pode passar um pouco de 1 no ressalto).</summary>
		public double Morph;

		readonly MauiColor _fill = Theme.Get<MauiColor>("BtSurface");
		readonly MauiColor _stroke = Theme.Get<MauiColor>("BtCardBorder");
		readonly MauiColor _shadow = Colors.Black.WithAlpha(0.5f);

		/// <summary>Tamanho e canto do fundo neste ponto da animação (as mesmas contas para o recorte da régua).</summary>
		public static (double Width, double Height, double Radius) ShapeFor(double morph)
		{
			var p = Math.Clamp(morph, 0, 1);
			return (ButtonSize + (CardWidth - ButtonSize) * morph,
				ButtonSize + (CardHeight - ButtonSize) * morph,
				ButtonSize / 2 + (CardRadius - ButtonSize / 2) * p);
		}

		public void Draw(ICanvas canvas, RectF rect)
		{
			var (width, height, radius) = ShapeFor(Morph);
			var box = new RectF(rect.Right - Pad - (float)width, rect.Center.Y - (float)height / 2, (float)width, (float)height);
			canvas.Antialias = true;

			canvas.SaveState();
			canvas.SetShadow(new SizeF(0, 5), 16, _shadow);
			canvas.FillColor = _fill;
			canvas.FillRoundedRectangle(box, radius);
			canvas.RestoreState();

			// A borda fica por dentro, como no Border.
			canvas.StrokeColor = _stroke;
			canvas.StrokeSize = 1;
			canvas.DrawRoundedRectangle(box.Inflate(-0.5f, -0.5f), Math.Max(0, radius - 0.5));
		}
	}

	/// <summary>
	/// O "+" do botão: um disco azul com um degradê suave (mais claro em cima à esquerda), o "+" escuro
	/// com pontas redondas e um aro fino azul à volta, a separá-lo do fundo escuro do botão.
	/// </summary>
	sealed class ZoomButtonDrawable : IDrawable
	{
		readonly MauiColor _accent = Theme.Get<MauiColor>("BtAccent");
		readonly MauiColor _onAccent = Theme.Get<MauiColor>("BtOnAccent");

		public void Draw(ICanvas canvas, RectF rect)
		{
			canvas.Antialias = true;
			var cx = rect.Center.X;
			var cy = rect.Center.Y;

			canvas.StrokeColor = _accent.WithAlpha(0.3f);
			canvas.StrokeSize = 1.5f;
			canvas.DrawCircle(cx, cy, 24);

			const float disc = 19;
			var bounds = new RectF(cx - disc, cy - disc, disc * 2, disc * 2);
			canvas.SetFillPaint(new LinearGradientPaint
			{
				StartColor = _accent.AddLuminosity(0.1f),
				EndColor = _accent.AddLuminosity(-0.12f),
				StartPoint = new Point(0, 0),
				EndPoint = new Point(1, 1),
			}, bounds);
			canvas.FillCircle(cx, cy, disc);

			canvas.StrokeColor = _onAccent;
			canvas.StrokeSize = 3.2f;
			canvas.StrokeLineCap = LineCap.Round;
			canvas.DrawLine(cx - 7, cy, cx + 7, cy);
			canvas.DrawLine(cx, cy - 7, cx, cy + 7);
		}
	}

	/// <summary>Desenha a barra da distância, o + e o −, a régua com os traços e a bolinha do nível atual.</summary>
	sealed class ZoomScaleDrawable : IDrawable
	{
		public const float BarLeft = 16, BarY = 46, BarMaxWidth = 96;
		public const float TrackX = 104, PlusY = 84, TrackTop = 116;
		public const float LabelLeft = 8, LabelWidth = 76;
		const float GlyphRadius = 15;

		public double MinZoom = 9, MaxZoom = 19, Zoom = 14;
		public float BarWidth = 60;
		public float Press;     // 0 → 1: a bolinha cresce com o dedo na régua
		public bool CanZoomIn = true, CanZoomOut = true, PlusPressed, MinusPressed;

		public float Bottom => (float)CardHeight - 70;
		float MinusY => (float)CardHeight - 36;

		readonly MauiColor _accent = Theme.Get<MauiColor>("BtAccent");
		readonly MauiColor _onAccent = Theme.Get<MauiColor>("BtOnAccent");
		readonly MauiColor _track = Theme.Get<MauiColor>("BtCardBorder");
		readonly MauiColor _button = Theme.Get<MauiColor>("BtBgBottom"); // + e −: azul sobre quase preto
		readonly MauiColor _light = Theme.Get<MauiColor>("BtTextLight");
		readonly MauiColor _soft = Theme.Get<MauiColor>("BtTextSoft");

		public float YFor(double zoom) =>
			(float)(Bottom - (zoom - MinZoom) / Math.Max(0.01, MaxZoom - MinZoom) * (Bottom - TrackTop));

		public double ZoomFor(float y) =>
			Math.Clamp(MinZoom + (Bottom - y) / (Bottom - TrackTop) * (MaxZoom - MinZoom), MinZoom, MaxZoom);

		public void Draw(ICanvas canvas, RectF dirtyRect)
		{
			canvas.Antialias = true;
			canvas.StrokeLineCap = LineCap.Round;

			// Escala do mapa: a barra tem o comprimento da distância escrita por cima.
			canvas.StrokeColor = _light;
			canvas.StrokeSize = 2;
			canvas.DrawLine(BarLeft, BarY, BarLeft + BarWidth, BarY);
			canvas.DrawLine(BarLeft, BarY - 5, BarLeft, BarY);
			canvas.DrawLine(BarLeft + BarWidth, BarY - 5, BarLeft + BarWidth, BarY);

			// + em cima e − em baixo (apagados quando já não fazem nada).
			DrawGlyph(canvas, PlusY, plus: true, CanZoomIn, PlusPressed);
			DrawGlyph(canvas, MinusY, plus: false, CanZoomOut, MinusPressed);

			// Régua: calha escura com um traço por nível de zoom.
			canvas.StrokeColor = _track;
			canvas.StrokeSize = 4;
			canvas.DrawLine(TrackX, TrackTop, TrackX, Bottom);

			canvas.StrokeSize = 1.5f;
			canvas.StrokeColor = _soft.WithAlpha(0.45f);
			for (var level = Math.Ceiling(MinZoom); level <= MaxZoom; level++)
			{
				var y = YFor(level);
				canvas.DrawLine(TrackX - 13, y, TrackX - 8, y);
			}
			canvas.StrokeSize = 2;
			canvas.StrokeColor = _light;
			foreach (var (level, _) in ScaleLevels)
			{
				if (level < MinZoom - 0.01 || level > MaxZoom)
					continue;
				var y = YFor(level);
				canvas.DrawLine(TrackX - 16, y, TrackX - 8, y);
			}

			// Barra azul do fundo até à bolinha.
			var thumbY = YFor(Zoom);
			canvas.StrokeColor = _accent;
			canvas.StrokeSize = 4;
			canvas.DrawLine(TrackX, Bottom, TrackX, thumbY);

			// Bolinha: um halo que cresce com o dedo, aro escuro e centro azul.
			var radius = 9 + 3 * Press;
			canvas.FillColor = _accent.WithAlpha(0.12f + 0.18f * Press);
			canvas.FillCircle(TrackX, thumbY, radius + 4 + 3 * Press);
			canvas.FillColor = _onAccent;
			canvas.FillCircle(TrackX, thumbY, radius + 2);
			canvas.FillColor = _accent;
			canvas.FillCircle(TrackX, thumbY, radius);
		}

		void DrawGlyph(ICanvas canvas, float y, bool plus, bool enabled, bool pressed)
		{
			canvas.FillColor = pressed && enabled ? _accent.WithAlpha(0.35f) : _button;
			canvas.FillCircle(TrackX, y, GlyphRadius);
			canvas.StrokeColor = enabled ? _accent : _soft.WithAlpha(0.4f);
			canvas.StrokeSize = 2.5f;
			canvas.DrawLine(TrackX - 6, y, TrackX + 6, y);
			if (plus)
				canvas.DrawLine(TrackX, y - 6, TrackX, y + 6);
		}
	}
}

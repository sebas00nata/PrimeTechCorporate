using BussTrack.Models;

namespace BussTrack.Views;

/// <summary>
/// A linha desenhada do Início: uma reta com as paragens como bolinhas e o autocarro a andar.
/// É um só quadro (<see cref="GraphicsView"/>): trocar de autocarro ou de hora só redesenha,
/// nunca obriga a medir outra vez (regras das trocas de separador, roteiro secção 3.2).
/// A lógica (que paragens, onde está o autocarro, textos) está em <see cref="LineSketch"/>.
/// </summary>
public sealed class LineSketchView : GraphicsView, IDrawable
{
	const float Side = 24;        // margem de cada lado da reta
	const float LineY = 34;       // altura da reta
	const float HomeLabelY = 0;   // texto de casa, por cima da reta
	const float NamesY = 50;      // nomes das paragens, por baixo
	const float CaptionY = 74;    // "Parte de … às …"
	const float TextHeight = 18;
	const float NeighbourMinSpacing = 110; // abaixo disto não cabem os nomes da paragem antes e depois de casa

	static readonly Microsoft.Maui.Graphics.Font Regular = new("OpenSansRegular");
	static readonly Microsoft.Maui.Graphics.Font Semibold = new("OpenSansSemibold");

	Color _lineColor = Colors.Transparent;
	TimeSpan? _now;
	bool _switching;

	public LineSketchView()
	{
		Drawable = this;
		BackgroundColor = Colors.Transparent;
	}

	public LineSketch? Sketch { get; private set; }

	/// <summary>Põe outro autocarro na linha. Com movimento, uma passagem curta (~200 ms); sem, imediata.</summary>
	public async void Show(LineSketch sketch, Color lineColor, TimeSpan? now)
	{
		var animate = Sketch is not null && !Motion.IsReduced && !_switching;
		if (animate)
		{
			_switching = true;
			await this.FadeToAsync(0, 100, Easing.SinIn);
		}

		Sketch = sketch;
		_lineColor = lineColor;
		Tick(now);

		if (animate)
		{
			await this.FadeToAsync(1, 100, Easing.SinOut);
			_switching = false;
		}
		else
		{
			Opacity = 1;
		}
	}

	/// <summary>Muda só a hora (o autocarro anda) e redesenha. <paramref name="now"/> null = autocarro de amanhã.</summary>
	public void Tick(TimeSpan? now)
	{
		_now = now;
		if (Sketch is not null)
			SemanticProperties.SetDescription(this, Sketch.Describe(now));
		Invalidate();
	}

	void IDrawable.Draw(ICanvas canvas, RectF rect)
	{
		if (Sketch is not { } sketch || sketch.Stops.Count < 2)
			return;

		var count = sketch.Stops.Count;
		var left = rect.Left + Side;
		var right = rect.Right - Side;
		var spacing = (right - left) / (count - 1);
		float X(int i) => left + spacing * i;

		var position = _now is { } now ? (float)sketch.BusPosition(now) : 0f;
		var busX = left + (right - left) * position;
		var remaining = _lineColor.WithAlpha(0.35f);

		// Reta: cheia até ao autocarro, clara depois; tracejada onde há paragens escondidas ("…").
		canvas.StrokeLineCap = LineCap.Round;
		for (var i = 0; i < count - 1; i++)
		{
			var x1 = X(i);
			var x2 = X(i + 1);
			// Pontos redondos (traço quase nulo + ponta redonda) no lugar das paragens escondidas.
			canvas.StrokeDashPattern = sketch.GapAfter[i] ? [0.01f, 2.2f] : null;
			canvas.StrokeSize = 4;
			if (busX > x1)
			{
				canvas.StrokeColor = _lineColor;
				canvas.DrawLine(x1, LineY, Math.Min(busX, x2), LineY);
			}
			if (busX < x2)
			{
				canvas.StrokeColor = remaining;
				canvas.DrawLine(Math.Max(busX, x1), LineY, x2, LineY);
			}
		}
		canvas.StrokeDashPattern = null;

		// Bolinhas: casa é um anel maior, oco.
		var background = Theme.Get<Color>("BtBgTop");
		for (var i = 0; i < count; i++)
		{
			var x = X(i);
			var passed = busX >= x;
			if (sketch.Stops[i].IsHome)
			{
				canvas.FillColor = background;
				canvas.FillCircle(x, LineY, 9);
				canvas.StrokeColor = _lineColor;
				canvas.StrokeSize = 3;
				canvas.DrawCircle(x, LineY, 9);
			}
			else
			{
				canvas.FillColor = passed ? _lineColor : remaining;
				canvas.FillCircle(x, LineY, 6);
			}
		}

		// Texto de casa, por cima da reta (não colide com os nomes por baixo).
		var homeX = X(sketch.HomeIndex);
		canvas.Font = Semibold;
		canvas.FontSize = 13;
		canvas.FontColor = Theme.Get<Color>("BtTextPrimary");
		DrawLabel(canvas, sketch.HomeLabel(_now), homeX, HomeLabelY, rect, sketch.HomeIndex, count, centerWidth: float.MaxValue);

		// Nomes por baixo: a origem e o destino sempre; os vizinhos de casa só se couberem.
		canvas.Font = Regular;
		canvas.FontSize = 12;
		canvas.FontColor = Theme.Get<Color>("BtTextSoft");
		for (var i = 0; i < count; i++)
		{
			if (i == sketch.HomeIndex)
				continue;
			var isEnd = i == 0 || i == count - 1;
			if (!isEnd && spacing < NeighbourMinSpacing)
				continue;
			DrawLabel(canvas, sketch.Stops[i].Town, X(i), NamesY, rect, i, count, centerWidth: spacing);
		}

		if (sketch.Caption(_now) is { } caption)
		{
			canvas.FontColor = Theme.Get<Color>("BtTextSoft");
			canvas.DrawString(caption, rect.Left + Side - 6, CaptionY, rect.Width - 2 * Side + 12, TextHeight,
				HorizontalAlignment.Left, VerticalAlignment.Center);
		}

		// O autocarro: uma cápsula com o número da linha.
		const float BusWidth = 36, BusHeight = 20;
		var busLeft = Math.Clamp(busX - BusWidth / 2, rect.Left + 2, rect.Right - BusWidth - 2);
		canvas.FillColor = _lineColor;
		canvas.FillRoundedRectangle(busLeft, LineY - BusHeight / 2, BusWidth, BusHeight, 10);
		canvas.Font = Semibold;
		canvas.FontSize = 11;
		canvas.FontColor = Colors.White;
		canvas.DrawString(sketch.Trip.LineNumber, busLeft, LineY - BusHeight / 2, BusWidth, BusHeight,
			HorizontalAlignment.Center, VerticalAlignment.Center);
	}

	/// <summary>
	/// Um texto junto da bolinha i: a primeira alinha à esquerda, a última à direita, as outras ao centro
	/// (com <paramref name="centerWidth"/> de largura, sem sair do quadro).
	/// </summary>
	static void DrawLabel(ICanvas canvas, string text, float x, float y, RectF rect, int index, int count, float centerWidth)
	{
		// Sozinho na fila (o texto de casa) pode usar a largura toda; com vizinhos, só metade.
		var half = centerWidth >= rect.Width ? rect.Width - Side : rect.Width / 2 - Side / 2;
		if (index == 0)
		{
			canvas.DrawString(text, x - 6, y, half, TextHeight, HorizontalAlignment.Left, VerticalAlignment.Center);
		}
		else if (index == count - 1)
		{
			canvas.DrawString(text, x + 6 - half, y, half, TextHeight, HorizontalAlignment.Right, VerticalAlignment.Center);
		}
		else
		{
			var width = Math.Min(centerWidth, rect.Width);
			var labelLeft = Math.Clamp(x - width / 2, rect.Left, rect.Right - width);
			canvas.DrawString(text, labelLeft, y, width, TextHeight, HorizontalAlignment.Center, VerticalAlignment.Center);
		}
	}
}

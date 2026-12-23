using BussTrack.Models;

namespace BussTrack.Views;

/// <summary>
/// A linha das boas-vindas: desenha-se uma vez, da esquerda para a direita, e o autocarro chega à última
/// paragem e fica parado. É o mesmo desenho da linha do Início (<see cref="LineSketchView"/>), sem dados.
/// Só decoração: o TalkBack não a lê.
/// </summary>
public sealed class WelcomeRoadView : GraphicsView, IDrawable
{
	const string AnimationName = "linha";
	const uint RevealMs = 1100;
	const int StopCount = 4;
	const float BusWidth = 40;
	const float BusHeight = 22;

	/// <summary>O ecrã de abertura do Android ainda se está a esbater quando a página se desenha pela primeira vez.</summary>
	static readonly TimeSpan SplashFade = TimeSpan.FromMilliseconds(300);

	double _reveal = 1;
	bool _waitingFirstDraw;

	public WelcomeRoadView()
	{
		Drawable = this;
		BackgroundColor = Colors.Transparent;
		HeightRequest = 40;
		InputTransparent = true;
		AutomationProperties.SetIsInAccessibleTree(this, false);
	}

	/// <summary>
	/// Desenha a linha uma vez. Com "reduzir movimento" fica logo completa. Só começa depois de a página se ver:
	/// no arranque, o ecrã de abertura tapava a animação toda.
	/// </summary>
	public void Play()
	{
		if (Motion.IsReduced)
			return;
		_waitingFirstDraw = true;
		SetReveal(0);
	}

	void Start()
	{
		// Quem toca logo em "Continuar sem conta" fecha a página antes disto: sem página, animar é um erro.
		if (Handler is null)
			return;
		new Animation(SetReveal, 0, 1, Easing.CubicInOut)
			.Commit(this, AnimationName, 16, RevealMs, finished: (_, _) => SetReveal(1));
	}

	void SetReveal(double value)
	{
		_reveal = value;
		Invalidate();
	}

	void IDrawable.Draw(ICanvas canvas, RectF rect)
	{
		if (_waitingFirstDraw)
		{
			_waitingFirstDraw = false;
			Dispatcher.DispatchDelayed(SplashFade, Start);
		}

		var accent = Theme.Get<Color>("BtAccent");
		var y = rect.Center.Y;
		var left = rect.Left + 6;
		var right = rect.Right - BusWidth / 2;
		float X(double fraction) => (float)(left + (right - left) * fraction);

		canvas.StrokeLineCap = LineCap.Round;
		canvas.StrokeSize = 4;
		canvas.StrokeColor = accent;
		var end = SketchReveal.LineEnd(_reveal);
		if (end > 0)
			canvas.DrawLine(left, y, X(end), y);

		canvas.FillColor = accent;
		for (var i = 0; i < StopCount - 1; i++)
			canvas.FillCircle(X(i / (StopCount - 1.0)), y, 6 * (float)SketchReveal.StopShown(i, StopCount, _reveal));

		// O autocarro de lado, como no logótipo: corpo branco, janelas, faixa azul e rodas.
		var x = Math.Max(rect.Left, X(SketchReveal.BusAt(1, _reveal)) - BusWidth / 2);
		var top = y - BusHeight / 2 - 3;
		var dark = Theme.PageTop;
		canvas.FillColor = Colors.White;
		canvas.FillRoundedRectangle(x, top, BusWidth, BusHeight, 5);
		canvas.FillColor = dark;
		for (var i = 0; i < 3; i++)
			canvas.FillRoundedRectangle(x + 4 + i * 11.5f, top + 4, 9, 7, 1.5f);
		canvas.FillColor = accent;
		canvas.FillRectangle(x, top + 14, BusWidth, 2);
		foreach (var wheel in (ReadOnlySpan<float>)[x + 10, x + BusWidth - 10])
		{
			canvas.FillColor = dark;
			canvas.FillCircle(wheel, top + BusHeight, 5);
			canvas.FillColor = Colors.White;
			canvas.FillCircle(wheel, top + BusHeight, 3.5f);
		}
	}
}

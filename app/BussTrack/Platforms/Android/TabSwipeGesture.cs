using Android.Views;
using BussTrack.Models;
using BussTrack.Views;

namespace BussTrack;

/// <summary>
/// Deteta o deslize entre separadores. A <see cref="MainActivity"/> passa-lhe todos os toques antes das
/// vistas. Enquanto não se sabe o que o dedo quer, o toque segue normalmente para as vistas (listas,
/// botões, mapa). Quando o gesto é claramente para o lado, fica com ele e manda um "cancelar" às vistas,
/// como faz o ViewPager do Android: a lista não faz scroll e o toque não vira clique.
/// Ver planeamento/specs/2026-12-11-deslize-separadores-design.md.
/// </summary>
sealed class TabSwipeGesture
{
	enum State { Idle, Undecided, Swiping, Ignored }

	readonly Android.App.Activity _activity;
	readonly float _slopPx;
	State _state;
	float _downX, _downY, _startX;
	VelocityTracker? _velocity;

	public TabSwipeGesture(Android.App.Activity activity)
	{
		_activity = activity;
		_slopPx = ViewConfiguration.Get(activity)!.ScaledTouchSlop;
	}

	static float Density => Android.App.Application.Context.Resources!.DisplayMetrics!.Density;

	/// <summary>Devolve true se o deslize ficou com o toque (não vai para as vistas).</summary>
	public bool Handle(MotionEvent e, Func<MotionEvent, bool> passDown)
	{
		var page = TabHostPage.Current;
		if (page is null)
			return false;

		switch (e.ActionMasked)
		{
			case MotionEventActions.Down:
				Reset();
				_downX = e.RawX;
				_downY = e.RawY;
				_state = CanStart(page, e) ? State.Undecided : State.Ignored;
				if (_state == State.Undecided)
				{
					page.FinishSettle(); // um toque a meio da animação acaba-a logo
					_velocity = VelocityTracker.Obtain();
					_velocity!.AddMovement(e);
				}
				return false;

			case MotionEventActions.PointerDown:
				// Um segundo dedo (zoom, por exemplo): se ainda não era deslize, já não vai ser.
				if (_state == State.Undecided)
					_state = State.Ignored;
				return _state == State.Swiping;

			case MotionEventActions.Move:
				_velocity?.AddMovement(e);
				if (_state == State.Undecided)
				{
					var start = TabSwipeMath.Classify(e.RawX - _downX, e.RawY - _downY, _slopPx);
					if (start == TabSwipeMath.SwipeStart.Vertical)
						_state = State.Ignored;
					else if (start == TabSwipeMath.SwipeStart.Horizontal)
					{
						_state = State.Swiping;
						_startX = e.RawX; // conta a partir daqui: a página não dá um salto
						using (var cancel = MotionEvent.Obtain(e)!)
						{
							cancel.Action = MotionEventActions.Cancel;
							passDown(cancel);
						}
						page.BeginSwipe();
					}
				}
				if (_state != State.Swiping)
					return false;
				page.UpdateSwipe((e.RawX - _startX) / Density);
				return true;

			case MotionEventActions.Up:
			case MotionEventActions.Cancel:
				// Com a app ocupada, o Android pode juntar o arrasto todo e entregar só o toque e o levantar
				// do dedo. Se o dedo levantou longe e para o lado, é um deslize: as vistas recebem um
				// "cancelar" em vez do levantar (assim o toque não vira clique).
				if (_state == State.Undecided && e.ActionMasked == MotionEventActions.Up
					&& TabSwipeMath.Classify(e.RawX - _downX, e.RawY - _downY, _slopPx) == TabSwipeMath.SwipeStart.Horizontal)
				{
					using (var cancel = MotionEvent.Obtain(e)!)
					{
						cancel.Action = MotionEventActions.Cancel;
						passDown(cancel);
					}
					var jump = (e.RawX - _downX) / Density;
					Reset();
					page.BeginSwipe();
					page.UpdateSwipe(jump);
					page.EndSwipe(jump, 0);
					return true;
				}
				if (_state != State.Swiping)
				{
					Reset();
					return false;
				}
				_velocity?.AddMovement(e);
				_velocity?.ComputeCurrentVelocity(1000); // px/s
				var velocity = (_velocity?.XVelocity ?? 0) / Density;
				var dx = (e.RawX - _startX) / Density;
				Reset();
				page.EndSwipe(dx, e.ActionMasked == MotionEventActions.Cancel ? 0 : velocity);
				return true;

			default:
				return _state == State.Swiping;
		}
	}

	void Reset()
	{
		_state = State.Idle;
		_velocity?.Recycle();
		_velocity = null;
	}

	/// <summary>
	/// Este toque pode virar deslize? Não no Mapa (fora da barra) e não se começar em cima de algo que
	/// ainda desliza para o lado (listas horizontais): essas continuam a deslizar.
	/// </summary>
	bool CanStart(TabHostPage page, MotionEvent e)
	{
		if (e.PointerCount > 1)
			return false;
		if (page.Handler?.PlatformView is not Android.Views.View pageView)
			return false;
		var location = new int[2];
		pageView.GetLocationOnScreen(location);
		if (!page.CanSwipe((e.RawY - location[1]) / Density))
			return false;
		var decor = _activity.Window?.DecorView;
		return decor is null || !StartsOnHorizontalScroller(decor, (int)e.RawX, (int)e.RawY);
	}

	static bool StartsOnHorizontalScroller(Android.Views.View view, int x, int y)
	{
		if (view.Visibility != ViewStates.Visible)
			return false;
		var rect = new Android.Graphics.Rect();
		if (!view.GetGlobalVisibleRect(rect) || !rect.Contains(x, y))
			return false;
		if (view.CanScrollHorizontally(1) || view.CanScrollHorizontally(-1))
			return true;
		if (view is ViewGroup group)
		{
			for (var i = group.ChildCount - 1; i >= 0; i--)
			{
				if (group.GetChildAt(i) is { } child && StartsOnHorizontalScroller(child, x, y))
					return true;
			}
		}
		return false;
	}
}

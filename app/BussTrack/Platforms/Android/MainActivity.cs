using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace BussTrack;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	TabSwipeGesture? _tabSwipe;

	/// <summary>
	/// Todos os toques passam primeiro pelo deslize entre separadores (ver TabSwipeGesture.cs):
	/// só ficam com ele quando o dedo vai claramente para o lado.
	/// </summary>
	public override bool DispatchTouchEvent(MotionEvent? e)
	{
		if (e is null)
			return base.DispatchTouchEvent(e);
		_tabSwipe ??= new TabSwipeGesture(this);
		return _tabSwipe.Handle(e, ev => base.DispatchTouchEvent(ev)) || base.DispatchTouchEvent(e);
	}
}

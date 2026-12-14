using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace BussTrack;

// O site abre a app com busstrack://entrar?codigo=… (ver Services/LoginLinkHandler.cs).
[IntentFilter([Intent.ActionView],
	Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
	DataScheme = "busstrack", DataHost = "entrar")]
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	TabSwipeGesture? _tabSwipe;

	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);
		// Só no primeiro arranque: ao rodar o ecrã o Android volta a entregar o mesmo link.
		if (savedInstanceState is null)
			OpenLink(Intent);
	}

	/// <summary>A app já estava aberta (SingleTop): o link chega aqui.</summary>
	protected override void OnNewIntent(Intent? intent)
	{
		base.OnNewIntent(intent);
		OpenLink(intent);
	}

	static void OpenLink(Intent? intent)
	{
		if (intent?.Action == Intent.ActionView && intent.DataString is { } link
			&& Uri.TryCreate(link, UriKind.Absolute, out var uri))
			_ = BussTrack.Services.LoginLinkHandler.HandleAsync(uri);
	}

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

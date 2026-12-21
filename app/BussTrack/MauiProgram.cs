using BussTrack.Services;
using BussTrack.ViewModels;
using BussTrack.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;
using SkiaSharp.Views.Maui.Controls.Hosting;
#if ANDROID
using Microsoft.Maui.Platform;
#endif

namespace BussTrack;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseSkiaSharp() // necessário para o mapa (Mapsui)
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Servidor (Supabase): horários com cópia no telemóvel, contas e favoritas.
		// Os JSON que vêm com a app (MockBusDataService) servem na primeira vez sem rede.
		builder.Services.AddSingleton<SupabaseConnection>();
		builder.Services.AddSingleton<MockBusDataService>();
		builder.Services.AddSingleton<IBusDataService, SupabaseBusDataService>();
		builder.Services.AddSingleton<AccountService>();
		builder.Services.AddSingleton<FavoritesSync>();
		// Boas-vindas no arranque (Entrar, Criar conta, Continuar sem conta): ver Models/WelcomeGate.cs.
		builder.Services.AddSingleton<Models.IFlagStore, PreferencesFlagStore>();
		builder.Services.AddSingleton<Models.WelcomeGate>();
		builder.Services.AddTransient<WelcomePage>();

		builder.Services.AddTransient<HomeViewModel>();
		builder.Services.AddTransient<HomePage>();
		builder.Services.AddTransient<MapPage>();
		builder.Services.AddTransient<SchedulesPage>();
		builder.Services.AddTransient<LinesPage>();
		builder.Services.AddTransient<ProfilePage>();
		// A única página: tem os 5 separadores e troca-os sem o Shell (ver TabHostPage.cs).
		builder.Services.AddTransient<TabHostPage>();

		RemoveEntryUnderline();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}

	/// <summary>
	/// No Android as caixas de texto e as listas de escolha (Picker) têm uma linha por baixo;
	/// o design do BussTrack não a usa.
	/// </summary>
	static void RemoveEntryUnderline()
	{
		EntryHandler.Mapper.AppendToMapping("BtNoUnderline", (handler, view) =>
		{
#if ANDROID
			handler.PlatformView.BackgroundTintList =
				Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());
#endif
		});
		PickerHandler.Mapper.AppendToMapping("BtNoUnderline", (handler, view) =>
		{
#if ANDROID
			handler.PlatformView.BackgroundTintList =
				Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());
#endif
		});
	}
}

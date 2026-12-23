namespace BussTrack.Views;

/// <summary>Acesso às cores e estilos de Resources/Styles a partir do código C#.</summary>
static class Theme
{
	/// <summary>
	/// Vai buscar uma cor ou estilo. Procura em cada ficheiro, porque há nomes repetidos
	/// com tipos diferentes (ex.: "BtCard" é uma cor e também um estilo).
	/// </summary>
	public static T Get<T>(string key)
	{
		var resources = Application.Current!.Resources;
		foreach (var dictionary in resources.MergedDictionaries.Prepend(resources))
		{
			if (dictionary.TryGetValue(key, out var value) && value is T typed)
				return typed;
		}
		throw new KeyNotFoundException($"Falta o recurso '{key}' ({typeof(T).Name}) em Resources/Styles.");
	}

	/// <summary>A cor de cima do fundo neste momento (muda com a hora, ver <see cref="Models.DayTint"/>).</summary>
	public static Color PageTop => PageGradient[0].Color;

	/// <summary>Acerta o fundo de todas as páginas pela hora. O degradê é um só, partilhado por todas.</summary>
	public static void ApplyDayTint()
	{
		var (r, g, b) = Models.DayTint.TopAt(DateTime.Now.TimeOfDay);
		var color = Color.FromRgb(r, g, b);
		if (!color.Equals(PageTop))
			PageGradient[0].Color = color;
	}

	static GradientStopCollection PageGradient => Get<LinearGradientBrush>("BtPageBackground").GradientStops;
}

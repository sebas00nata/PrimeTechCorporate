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
}

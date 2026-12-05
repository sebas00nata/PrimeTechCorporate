namespace BussTrack.Services;

/// <summary>
/// Recado de um ecrã para o ecrã Linhas: "abre já a viagem de X para Y".
/// O Início escreve aqui (ex.: quando se procura "Lisboa") e o Linhas lê e apaga quando aparece.
/// </summary>
public static class TripRequest
{
	public const string HomeTown = "Samora Correia";

	/// <summary>A paragem principal de Samora Correia (onde param a 901, a 902 e a 903).</summary>
	public const string HomeStop = "Samora Correia (Estação)";

	public static string? From { get; private set; }
	public static string? To { get; private set; }

	public static void Set(string from, string to)
	{
		From = from;
		To = to;
	}

	/// <summary>Devolve o pedido que houver e esquece-o (só se usa uma vez).</summary>
	public static (string From, string To)? Take()
	{
		if (From is null || To is null)
			return null;
		var request = (From, To);
		From = To = null;
		return request;
	}
}

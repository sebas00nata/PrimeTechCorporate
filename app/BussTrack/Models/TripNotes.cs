namespace BussTrack.Models;

/// <summary>
/// As letras das notas dos horários (as dos PDFs da Ribatejana, mais N e G para o horário de agosto)
/// passam a regras de cada autocarro. Serve os JSON da app e os dados do servidor.
/// </summary>
public static class TripNotes
{
	/// <summary>
	/// Cria o autocarro com as regras das letras <paramref name="codes"/>:
	/// A = só no período escolar, D = só fora dele, K = não a 13 de junho, L = não na Ascensão,
	/// N = não nos dias úteis de agosto, G = só nos dias úteis de agosto.
	/// O texto da nota junta só as letras de <paramref name="visibleNotes"/>, por esta ordem.
	/// </summary>
	public static BusTrip CreateTrip(
		string lineNumber,
		ServiceDays days,
		string codes,
		IReadOnlyList<TripStop> stops,
		IReadOnlyDictionary<string, string> visibleNotes) => new()
	{
		LineNumber = lineNumber,
		Days = days,
		Note = Describe(codes, visibleNotes),
		OnlyIn = codes.Contains('A') ? SchoolPeriod.School
			: codes.Contains('D') ? SchoolPeriod.Holidays
			: null,
		SkipsAugust = codes.Contains('N'),
		OnlyInAugust = codes.Contains('G'),
		SkipsAscension = codes.Contains('L'),
		SkipsJune13 = codes.Contains('K'),
		Stops = stops,
	};

	/// <summary>Ex.: "Só em período escolar · Não se faz na quinta-feira da Ascensão", ou null.</summary>
	static string? Describe(string codes, IReadOnlyDictionary<string, string> visibleNotes)
	{
		var texts = codes
			.Select(code => visibleNotes.GetValueOrDefault(code.ToString()))
			.OfType<string>()
			.ToList();
		return texts.Count == 0 ? null : string.Join(" · ", texts);
	}
}

namespace BussTrack.Models;

/// <summary>
/// A linha do autocarro a desenhar-se, da esquerda para a direita (Início e boas-vindas). Só contas, sem MAUI:
/// <c>t</c> é o andamento da animação (0 = nada desenhado, 1 = completa) e os resultados vão de 0 a 1.
/// </summary>
public static class SketchReveal
{
	/// <summary>Parte da animação que cada paragem leva a crescer, depois de a reta lá chegar.</summary>
	const double StopGrowth = 0.15;

	/// <summary>Até onde vai a reta. Acaba um pouco antes do fim, para a última paragem ainda crescer.</summary>
	public static double LineEnd(double t) => Math.Clamp(t / (1 - StopGrowth), 0, 1);

	/// <summary>Quanto se vê da paragem <paramref name="index"/> (tamanho e opacidade do nome).</summary>
	public static double StopShown(int index, int count, double t)
	{
		var reachedAt = count < 2 ? 0 : (1 - StopGrowth) * index / (count - 1);
		return Math.Clamp((t - reachedAt) / StopGrowth, 0, 1);
	}

	/// <summary>Onde vai o autocarro, a caminho de <paramref name="position"/>: anda com a reta e nunca a passa.</summary>
	public static double BusAt(double position, double t) => position * LineEnd(t);
}

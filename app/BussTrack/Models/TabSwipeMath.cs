namespace BussTrack.Models;

/// <summary>
/// As contas do deslize entre separadores (ver planeamento/specs/2026-12-11-deslize-separadores-design.md).
/// Tudo em dp. Sem MAUI, para se poder testar.
/// </summary>
public static class TabSwipeMath
{
	/// <summary>O gesto só é deslize se andar pelo menos isto mais para o lado do que para cima ou baixo.</summary>
	public const double Dominance = 1.5;
	/// <summary>Troca se a página andou mais do que esta parte da largura…</summary>
	public const double CommitFraction = 0.35;
	/// <summary>…ou se o dedo ia mais depressa do que isto (dp/s) nesse sentido.</summary>
	public const double FlingSpeed = 500;
	/// <summary>Nas pontas (sem separador desse lado) a página só anda esta parte do dedo.</summary>
	public const double EdgeResistance = 1.0 / 3;
	public const uint MinSettleMs = 120;
	public const uint MaxSettleMs = 260;

	public enum SwipeStart { Undecided, Horizontal, Vertical }

	/// <summary>Decide se o toque é um deslize para o lado, um scroll, ou se ainda não se sabe.</summary>
	public static SwipeStart Classify(double dx, double dy, double slop)
	{
		var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
		if (ax > slop && ax > Dominance * ay)
			return SwipeStart.Horizontal;
		return ay > slop ? SwipeStart.Vertical : SwipeStart.Undecided;
	}

	/// <summary>+1: vem o separador seguinte (dedo para a esquerda); −1: o anterior; 0: parado.</summary>
	public static int Direction(double dx) => dx < 0 ? 1 : dx > 0 ? -1 : 0;

	/// <summary>Quanto a página anda com o dedo: igual, ou um terço se não houver separador desse lado.</summary>
	public static double Follow(double dx, int index, int count)
	{
		var target = index + Direction(dx);
		return target < 0 || target >= count ? dx * EdgeResistance : dx;
	}

	/// <summary>Ao largar: troca de separador (true) ou volta ao sítio (false)?</summary>
	public static bool ShouldCommit(double dx, double velocity, double width, bool hasNeighbour)
	{
		if (!hasNeighbour || dx == 0 || width <= 0)
			return false;
		if (Math.Abs(dx) > width * CommitFraction)
			return true;
		return Math.Abs(velocity) > FlingSpeed && Math.Sign(velocity) == Math.Sign(dx);
	}

	/// <summary>Duração da animação que acaba o caminho que falta.</summary>
	public static uint SettleMs(double remaining, double width)
	{
		if (width <= 0)
			return MinSettleMs;
		var ms = MaxSettleMs * Math.Abs(remaining) / width;
		return (uint)Math.Round(Math.Clamp(ms, MinSettleMs, MaxSettleMs));
	}

	/// <summary>Onde fica o destaque da barra (índice com casas decimais) quando a página anda <paramref name="offset"/>.</summary>
	public static double IndicatorProgress(int index, double offset, double width, int count)
	{
		var progress = width > 0 ? index - offset / width : index;
		return Math.Clamp(progress, 0, count - 1);
	}
}

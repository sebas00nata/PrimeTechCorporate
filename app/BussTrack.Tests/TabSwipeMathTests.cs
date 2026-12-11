using BussTrack.Models;

namespace BussTrack.Tests;

public class TabSwipeMathTests
{
	[Theory]
	[InlineData(5, 0, TabSwipeMath.SwipeStart.Undecided)]
	[InlineData(10, 2, TabSwipeMath.SwipeStart.Horizontal)]
	[InlineData(-10, 2, TabSwipeMath.SwipeStart.Horizontal)]
	[InlineData(10, 8, TabSwipeMath.SwipeStart.Undecided)]   // ainda não decidiu
	[InlineData(2, 10, TabSwipeMath.SwipeStart.Vertical)]
	[InlineData(12, 9, TabSwipeMath.SwipeStart.Vertical)]    // não é claramente para o lado
	public void Classify_decide_pelo_slop_e_pela_direcao(double dx, double dy, TabSwipeMath.SwipeStart esperado)
		=> Assert.Equal(esperado, TabSwipeMath.Classify(dx, dy, slop: 8));

	[Theory]
	[InlineData(-30, 1)]
	[InlineData(30, -1)]
	[InlineData(0, 0)]
	public void Direction_dedo_para_a_esquerda_e_o_seguinte(double dx, int esperado)
		=> Assert.Equal(esperado, TabSwipeMath.Direction(dx));

	[Theory]
	[InlineData(0, 90, 30)]    // Início para a direita: não há anterior, elástico
	[InlineData(0, -90, -90)]
	[InlineData(4, -90, -30)]  // Perfil para a esquerda: não há seguinte
	[InlineData(2, 90, 90)]
	public void Follow_poe_elastico_nas_pontas(int index, double dx, double esperado)
		=> Assert.Equal(esperado, TabSwipeMath.Follow(dx, index, count: 5), 6);

	[Theory]
	[InlineData(-150, 0, true, true)]     // passou de 35 %
	[InlineData(-100, 0, true, false)]
	[InlineData(-40, -600, true, true)]   // atirado depressa
	[InlineData(-40, 600, true, false)]   // o dedo voltou para trás
	[InlineData(-300, 0, false, false)]   // não há separador desse lado
	[InlineData(-100, -400, true, false)]
	public void ShouldCommit_troca_por_distancia_ou_velocidade(double dx, double velocity, bool hasNeighbour, bool esperado)
		=> Assert.Equal(esperado, TabSwipeMath.ShouldCommit(dx, velocity, width: 400, hasNeighbour));

	[Theory]
	[InlineData(400, 260u)]
	[InlineData(0, 120u)]
	[InlineData(100, 120u)]
	[InlineData(300, 195u)]
	public void SettleMs_proporcional_ao_que_falta(double remaining, uint esperado)
		=> Assert.Equal(esperado, TabSwipeMath.SettleMs(remaining, width: 400));

	[Theory]
	[InlineData(1, -200, 1.5)]
	[InlineData(0, 100, 0)]
	[InlineData(4, -100, 4)]
	[InlineData(2, 100, 1.75)]
	public void IndicatorProgress_fica_entre_os_separadores(int index, double offset, double esperado)
		=> Assert.Equal(esperado, TabSwipeMath.IndicatorProgress(index, offset, width: 400, count: 5), 6);
}

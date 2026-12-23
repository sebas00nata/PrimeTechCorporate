namespace BussTrack.Views;

/// <summary>
/// Um separador da app (Início, Autocarros, Mapa, Horários, Perfil). Já não é uma página: as 5 vistas
/// ficam montadas ao mesmo tempo na <see cref="TabHostPage"/> e trocar de separador só as desloca,
/// sem o Android voltar a medir nada (ver planeamento/specs/2026-12-05-trocas-separador-design.md).
/// </summary>
/// <remarks>
/// Não pôr <c>SemanticProperties</c> aqui: a <see cref="TabHostPage"/> esconde as vistas escondidas do
/// TalkBack diretamente na vista do Android, e o MAUI podia escrever por cima disso.
/// Uma vista escondida não pode ter nada a correr (animações, relógios, textos a mudar).
/// </remarks>
public abstract class TabView : ContentView
{
	Task? _prepared;

	/// <summary>A rota do separador (ex.: "mapa"). Igual à da <see cref="Controls.GlassTabBar"/>.</summary>
	public abstract string Route { get; }

	/// <summary>O nome dito pelo TalkBack quando se chega a este separador.</summary>
	public abstract string TabTitle { get; }

	/// <summary>Trabalho feito uma só vez (ler dados, montar camadas). Pode correr antes de o separador se ver.</summary>
	protected virtual Task PrepareAsync() => Task.CompletedTask;

	/// <summary>
	/// true enquanto o separador está à vista (a <see cref="TabHostPage"/> muda-o antes de
	/// <see cref="OnTabAppearing"/> e de <see cref="OnTabDisappearing"/>). Depois de um <c>await</c>,
	/// ver isto antes de mexer no ecrã: entretanto pode-se ter mudado de separador.
	/// </summary>
	public bool IsShown { get; internal set; }

	/// <summary>
	/// Corre <see cref="PrepareAsync"/> uma só vez; as chamadas seguintes esperam pela mesma.
	/// Se falhar, não lança: regista o erro e a próxima chamada tenta outra vez
	/// (os OnTabAppearing são async void, e um erro lá dentro fechava a app).
	/// </summary>
	public Task EnsurePreparedAsync()
	{
		if (_prepareFailed)
		{
			_prepareFailed = false;
			_prepared = null; // falhou da última vez: tenta outra vez
		}
		return _prepared ??= PrepareSafelyAsync();
	}

	bool _prepareFailed;

	async Task PrepareSafelyAsync()
	{
		try
		{
			await PrepareAsync();
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"[separadores] preparar {Route} falhou: {ex}");
			_prepareFailed = true;
		}
	}

	/// <summary>
	/// As vistas que entram uma a seguir à outra na primeira visita (poucas: só as que cabem no ecrã).
	/// Vazio = o separador não tem entrada (o Mapa) ou trata dela (o Início).
	/// </summary>
	protected virtual IEnumerable<VisualElement> EntranceViews => [];

	bool _entered;

	/// <summary>A entrada a correr (acabada se não houver nenhuma): esperar por ela antes de mexer nos cartões.</summary>
	protected Task Entrance { get; private set; } = Task.CompletedTask;

	/// <summary>
	/// Faz a entrada, só na primeira visita. A <see cref="TabHostPage"/> chama isto com a vista ainda fora
	/// do ecrã, para os cartões não piscarem, e a entrada corre enquanto a página desliza.
	/// </summary>
	internal void PlayEntrance()
	{
		if (_entered)
			return;
		_entered = true;
		Entrance = Motion.Enter(this, EntranceViews);
	}

	/// <summary>O deslize voltou para trás: acaba a entrada (fora do ecrã nada corre) e guarda-a para a visita a sério.</summary>
	internal void CancelEntrance()
	{
		if (Entrance.IsCompleted)
			return;
		Motion.FinishEntrance(this);
		_entered = false;
	}

	/// <summary>O separador passou a ver-se (substitui o OnAppearing das páginas).</summary>
	public virtual void OnTabAppearing() { }

	/// <summary>O separador deixou de se ver (substitui o OnDisappearing das páginas).</summary>
	public virtual void OnTabDisappearing() { }
}

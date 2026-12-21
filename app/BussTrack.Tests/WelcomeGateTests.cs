using BussTrack.Models;

namespace BussTrack.Tests;

public class WelcomeGateTests
{
	sealed class FakeFlagStore : IFlagStore
	{
		public readonly Dictionary<string, bool> Values = new();
		public bool Get(string key, bool fallback) => Values.TryGetValue(key, out var value) ? value : fallback;
		public void Set(string key, bool value) => Values[key] = value;
	}

	[Fact]
	public void ShouldShow_IsTrue_OnFirstRun()
	{
		var gate = new WelcomeGate(new FakeFlagStore());

		Assert.True(gate.ShouldShow);
	}

	[Fact]
	public void MarkSeen_HidesWelcome()
	{
		var store = new FakeFlagStore();
		var gate = new WelcomeGate(store);

		gate.MarkSeen();

		Assert.False(gate.ShouldShow);
		Assert.True(store.Values["boas_vindas_vistas"]);
	}

	[Fact]
	public void Reset_ShowsWelcomeAgain()
	{
		var gate = new WelcomeGate(new FakeFlagStore());
		gate.MarkSeen();

		gate.Reset();

		Assert.True(gate.ShouldShow);
	}

	[Fact]
	public void MarkSeen_IsIdempotent()
	{
		var gate = new WelcomeGate(new FakeFlagStore());

		gate.MarkSeen();
		gate.MarkSeen();

		Assert.False(gate.ShouldShow);
	}

	// Entrar pelo Perfil ou pelo link do site (sem passar pelas boas-vindas) também conta como visto:
	// quem tem sessão nunca volta a ver este ecrã no arranque.
	[Fact]
	public void SessionStarted_AfterSignOut_HidesWelcome()
	{
		var gate = new WelcomeGate(new FakeFlagStore());
		gate.MarkSeen();
		gate.Reset();

		gate.SessionChanged(signedIn: true);

		Assert.False(gate.ShouldShow);
	}

	[Fact]
	public void SessionChanged_SignedOut_KeepsWelcomeState()
	{
		var gate = new WelcomeGate(new FakeFlagStore());

		gate.SessionChanged(signedIn: false);

		Assert.True(gate.ShouldShow);
	}
}

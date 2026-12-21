using BussTrack.Models;

namespace BussTrack.Services;

/// <summary>Sim/não guardados no telemóvel (Preferences), para o WelcomeGate.</summary>
public sealed class PreferencesFlagStore : IFlagStore
{
	public bool Get(string key, bool fallback) => Preferences.Default.Get(key, fallback);
	public void Set(string key, bool value) => Preferences.Default.Set(key, value);
}

using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.MatchView;

/// <summary>Keeps the settings in memory.</summary>
internal sealed class FakeSettings : ISettingsStore
{
    public ClientSettings Current { get; private set; } = new(0.6f, 0.8f, Language.English);

    public void Save(ClientSettings settings) => Current = settings;
}

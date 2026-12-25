using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

internal sealed class SettingsStore : ISettingsStore
{
    /// <summary>The music is this much louder than its slider says. The <c>Master</c> bus leaves room for it.</summary>
    public const float MusicGain = 1.15f;

    private readonly IClientEventBus _events;
    private readonly MenuStorage _storage;

    public SettingsStore(IClientEventBus events, MenuStorage storage)
    {
        (_events, _storage) = (events, storage);
        Current = storage.Settings;
        ApplyVolume(Current.MusicVolume, Current.EffectsVolume);
    }

    public ClientSettings Current { get; private set; }

    public void Save(ClientSettings settings)
    {
        Current = settings;
        _storage.Settings = settings;
        ApplyVolume(settings.MusicVolume, settings.EffectsVolume);
        _events.Publish(new SettingsChanged(settings));
    }

    /// <summary>Also used while a slider is being dragged, before the value is saved.</summary>
    public static void ApplyVolume(float music, float effects)
    {
        Apply(AudioBuses.Music, music * MusicGain);
        Apply(AudioBuses.Effects, effects);

        static void Apply(string name, float volume)
        {
            var bus = AudioServer.GetBusIndex(name);
            if (bus < 0) return;
            AudioServer.SetBusMute(bus, volume <= 0);
            AudioServer.SetBusVolumeLinear(bus, volume);
        }
    }
}

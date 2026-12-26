using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView;

/// <summary>Calm music behind a match, quieter than in the menu. It comes in slowly after the music of the menu, and ends before the result.</summary>
internal sealed partial class MatchMusic : AudioStreamPlayer
{
    private const float Volume = 0.5f, ComeSeconds = 3, LeaveSeconds = 0.6f;

    private readonly Motion _motion = new();

    public MatchMusic() => (Name, Bus, VolumeLinear) = ("Music", AudioBuses.Music, 0);

    public override void _Ready()
    {
        AddChild(_motion);
        Stream = GD.Load<AudioStream>("res://Modules/MatchView/Sounds/match_music.ogg");
        Play();
        _motion.Play(ComeSeconds, t => VolumeLinear = Volume * t);
    }

    public void Leave()
    {
        if (!Playing) return;
        _motion.Play(LeaveSeconds, t => VolumeLinear = Volume * (1 - t), Stop);
    }
}

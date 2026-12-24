using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>Where the scene of an ability is played.</summary>
internal enum EffectPlace
{
    /// <summary>On the pawn that uses the ability.</summary>
    Pawn,
    Target,
    Both,
}

/// <summary>Plays an effect scene and its sound by the name from the contracts. Without a scene it shows a simple burst.</summary>
internal sealed partial class EffectLibrary : Node3D
{
    private const double LifetimeSeconds = 3;

    private readonly Dictionary<string, (double Moment, EffectPlace Place)> _descriptions = [];

    /// <summary>
    /// A scene describes itself in the metadata of its root: <c>moment</c>, the seconds until its result should be seen,
    /// and <c>place</c>. So a new ability needs no code here.
    /// </summary>
    public (double Moment, EffectPlace Place) Describe(string name)
    {
        if (_descriptions.TryGetValue(name, out var known)) return known;

        var (moment, place) = (MatchTuning.DefaultMoment, EffectPlace.Pawn);
        if (Scene(name)?.GetState() is { } state)
        {
            for (var i = 0; i < state.GetNodePropertyCount(0); i++)
            {
                var value = state.GetNodePropertyValue(0, i);
                switch (state.GetNodePropertyName(0, i).ToString())
                {
                    case "metadata/moment": moment = value.AsDouble(); break;
                    case "metadata/place": Enum.TryParse(value.AsString(), ignoreCase: true, out place); break;
                }
            }
        }
        return _descriptions[name] = (moment, place);
    }

    /// <param name="position">Center of the tile, on its surface.</param>
    public void Play(string name, Vector3 position, Color color, bool withSound = true)
    {
        var effect = Scene(name) is { } scene ? scene.Instantiate<Node3D>() : Burst(color);
        if (effect is not null)
        {
            effect.Position = position;
            AddChild(effect);
            FreeLater(effect);
        }

        if (!withSound) return;
        foreach (var extension in new[] { "ogg", "wav" })
        {
            var soundPath = $"{AssetFolders.Sounds}{name}.{extension}";
            if (!ResourceLoader.Exists(soundPath)) continue;
            var player = new AudioStreamPlayer { Stream = GD.Load<AudioStream>(soundPath), Bus = AudioBuses.Effects, Autoplay = true };
            AddChild(player);
            FreeLater(player);
            break;
        }
    }

    /// <summary>A scene that repeats until it is freed, <c>null</c> when it is missing.</summary>
    public static Node3D? CreateLoop(string name) => Scene(name)?.Instantiate<Node3D>();

    private static PackedScene? Scene(string name)
    {
        var path = $"{AssetFolders.Effects}{name}.tscn";
        return ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path) : null;
    }

    private static CpuParticles3D Burst(Color color) => new()
    {
        Mesh = new SphereMesh
        {
            Radius = 0.07f,
            Height = 0.14f,
            RadialSegments = 8,
            Rings = 4,
            Material = new StandardMaterial3D
            {
                AlbedoColor = color,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        },
        Amount = 18,
        Lifetime = 0.7,
        OneShot = true,
        Explosiveness = 0.95f,
        Direction = Vector3.Up,
        Spread = 70,
        InitialVelocityMin = 1.8f,
        InitialVelocityMax = 3.4f,
        Gravity = new Vector3(0, -6, 0),
        Emitting = true,
    };

    // The timer belongs to the effect, so nothing is left behind when the match closes.
    private static void FreeLater(Node effect)
    {
        var timer = new Godot.Timer { WaitTime = LifetimeSeconds, OneShot = true, Autostart = true };
        timer.Timeout += effect.QueueFree;
        effect.AddChild(timer);
    }
}

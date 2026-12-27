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

    /// <summary>Practically invisible, but still drawn, because only a drawn effect prepares its shaders.</summary>
    private const float WarmUpScale = 0.01f;

    private readonly Dictionary<string, (double Moment, EffectPlace Place)> _descriptions = [];
    /// <summary>Kept for the whole match, otherwise a scene is read from the disk again each time it is played.</summary>
    private readonly Dictionary<string, PackedScene?> _scenes = [];
    private readonly Queue<Func<Node3D?>> _warmUp = [];
    private bool _isWarmingUp;

    /// <summary>Everything given to <see cref="WarmUp"/> has been drawn.</summary>
    public bool IsWarm { get; private set; }

    /// <summary>
    /// Shows every effect once, too small to be seen. Without this the game stops for a moment when an effect is played for
    /// the first time, because the graphics driver prepares its shaders only then.
    /// </summary>
    /// <param name="hidden">A place in view of the camera, inside the board.</param>
    /// <param name="others">Creates models which also appear for the first time during a match.</param>
    public void WarmUp(Vector3 hidden, params IEnumerable<Func<Node3D>> others)
    {
        var effects = ResourceLoader.ListDirectory(AssetFolders.Effects)
            .Where(file => file.EndsWith(".tscn"))
            .Select(file => (Func<Node3D?>)(() => Scene(file.GetBaseName())?.Instantiate<Node3D>()));
        foreach (var create in effects.Concat(others))
        {
            _warmUp.Enqueue(() =>
            {
                if (create() is not { } node) return null;
                (node.Position, node.Scale) = (hidden, Vector3.One * WarmUpScale);
                return node;
            });
        }
        _isWarmingUp = true;
        SetProcess(true);
    }

    /// <summary>One effect in a frame, so that the preparation itself does not stop the game for long.</summary>
    public override void _Process(double delta)
    {
        if (!_warmUp.TryDequeue(out var create))
        {
            // The last effect was added in the frame before, so it has been drawn by now.
            IsWarm = _isWarmingUp;
            SetProcess(false);
            return;
        }
        if (create() is not { } node) return;
        AddChild(node);
        FreeLater(node);
    }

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

        if (withSound) PlaySound(name);
    }

    public void PlaySound(string name)
    {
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
    public static Node3D? CreateLoop(string name) => LoadScene(name)?.Instantiate<Node3D>();

    private PackedScene? Scene(string name) =>
        _scenes.TryGetValue(name, out var known) ? known : _scenes[name] = LoadScene(name);

    private static PackedScene? LoadScene(string name)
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

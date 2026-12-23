using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Tests.Effects;

/// <summary>
/// Plays every effect with its sound on the real board, one after another. Not a part of the game.
/// Open it in Godot and press F6, or see the README in <c>Assets/Effects</c>.
/// </summary>
internal sealed partial class EffectPreview : Node3D
{
    /// <summary>How the pawn behaves: the second at which it appears or disappears. No entry means it just stands there.</summary>
    private static readonly Dictionary<string, (double Second, bool Appears)> PawnChanges = new()
    {
        [EffectNames.PawnCapture] = (0.1, false),
        [EffectNames.PawnLeaveBase] = (0.42, true),
        [EffectNames.PawnEnterHome] = (0.42, true),
        [EffectNames.Ability(Abilities.Teleport)] = (0.52, true),
        [EffectNames.Ability(Abilities.Backstab)] = (0.1, true),
    };

    private static readonly Dictionary<string, PawnTypeId> Pawns = new()
    {
        [EffectNames.Ability(Abilities.FoolsImmunity)] = PawnTypes.Jester,
        [EffectNames.Ability(Abilities.Teleport)] = PawnTypes.Wizard,
        [EffectNames.Ability(Abilities.PlaceTrap)] = PawnTypes.Trapper,
        [EffectNames.Ability(Abilities.Backstab)] = PawnTypes.Assassin,
    };

    private readonly Label _name = new() { Position = new(24, 16), ThemeTypeVariation = "TitleLabel" };
    private readonly AudioStreamPlayer _sound = new() { Bus = AudioBuses.Effects };

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new()
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new("#4b66a8"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new("#c9d4ff"),
                AmbientLightEnergy = 0.8f,
            },
        });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-52, -32, 0), LightEnergy = 1.7f, ShadowEnabled = true });
        AddChild(GD.Load<PackedScene>($"{AssetFolders.Models}{ModelNames.Board}.glb").Instantiate());
        var camera = new Camera3D { Position = new(-1, 5.4f, 8.6f), Fov = 34 };
        AddChild(camera);
        camera.LookAt(new Vector3(-1, 0.75f, 3));
        AddChild(_sound);
        AddChild(_name);
        _ = RunAsync();
    }

    private async Task RunAsync()
    {
        try
        {
            await PlayAllAsync();
        }
        catch (Exception exception)
        {
            GD.PrintErr(exception);
        }
        GetTree().Quit();
    }

    private async Task PlayAllAsync()
    {
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith("--effect="))?["--effect=".Length..];
        foreach (var name in EffectsEngineTests.EffectSceneNames.Where(name => only is null || name == only))
        {
            var pawn = CreatePawn(Pawns.GetValueOrDefault(name, PawnTypes.Wolf));
            _name.Text = name;
            if (PawnChanges.TryGetValue(name, out var change))
            {
                pawn.Visible = !change.Appears;
                GetTree().CreateTimer(0.3 + change.Second).Timeout += () => pawn.Visible = change.Appears;
            }
            await WaitAsync(0.3);

            var effect = GD.Load<PackedScene>($"{AssetFolders.Effects}{name}.tscn").Instantiate<Node3D>();
            effect.Position = pawn.Position;
            _sound.Stream = GD.Load<AudioStream>($"{AssetFolders.Sounds}{name}.wav");
            _sound.Play();
            AddChild(effect);
            await ToSignal(effect, Node.SignalName.TreeExited);
            pawn.QueueFree();
        }
    }

    private Node3D CreatePawn(PawnTypeId type)
    {
        var pawn = GD.Load<PackedScene>($"{AssetFolders.Models}{ModelNames.PawnBase}.glb").Instantiate<Node3D>();
        var head = GD.Load<PackedScene>($"{AssetFolders.Models}{ModelNames.PawnHead(type)}.glb").Instantiate();
        pawn.FindChild(ModelNames.HeadSocket, owned: false).AddChild(head);
        pawn.Position = new(-1, 0, 3);
        AddChild(pawn);
        return pawn;
    }

    private SignalAwaiter WaitAsync(double seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}

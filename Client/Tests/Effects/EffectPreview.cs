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
    private const float DieSize = 1.4f;
    private static readonly Vector3 Tile = new(-1, 0, 3);

    /// <summary>How the pawn behaves: the second at which it appears or disappears. No entry means it just stands there.</summary>
    private static readonly Dictionary<string, (double Second, bool Appears)> PawnChanges = new()
    {
        [EffectNames.PawnCapture] = (0.1, false),
        [EffectNames.PawnLeaveBase] = (0.42, true),
        [EffectNames.PawnEnterHome] = (0.42, true),
        [EffectNames.Ability(Abilities.Teleport)] = (0.52, true),
        [EffectNames.Ability(Abilities.Backstab)] = (0.1, true),
        [EffectNames.Ability(Abilities.Rebirth)] = (0.7, true),
    };

    private static readonly Dictionary<string, PawnTypeId> Pawns = new()
    {
        [EffectNames.Ability(Abilities.FoolsImmunity)] = PawnTypes.Jester,
        [EffectNames.Ability(Abilities.Teleport)] = PawnTypes.Wizard,
        [EffectNames.Ability(Abilities.PlaceTrap)] = PawnTypes.Trapper,
        [EffectNames.Ability(Abilities.Backstab)] = PawnTypes.Assassin,
        [EffectNames.Ability(Abilities.EternalFlame)] = PawnTypes.Inferno,
        [EffectNames.Ability(Abilities.SoulHarvest)] = PawnTypes.SoulCollector,
        [EffectNames.Ability(Abilities.Charge)] = PawnTypes.Chivalry,
        [EffectNames.Ability(Abilities.Starvation)] = PawnTypes.Famine,
        [EffectNames.Ability(Abilities.CallOfTheSea)] = PawnTypes.Siren,
        [EffectNames.Ability(Abilities.Cannonball)] = PawnTypes.Wolf,
        [EffectNames.Ability(Abilities.GrapplingHook)] = PawnTypes.Wolf,
        [EffectNames.Ability(Abilities.Rage)] = PawnTypes.Berserker,
        [EffectNames.Ability(Abilities.Rebirth)] = PawnTypes.Phoenix,
        [EffectNames.Ability(Abilities.Brew)] = PawnTypes.Alchemist,
        [EffectNames.Ability(Abilities.AncestralSpirits)] = PawnTypes.Shaman,
        [EffectNames.Ability(Abilities.RuneOfProtection)] = PawnTypes.Runemage,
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
                AmbientLightColor = new("#d9d6f5"),
                AmbientLightEnergy = 0.55f,
            },
        });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-52, -32, 0), LightEnergy = 0.85f, ShadowEnabled = true });
        foreach (var model in new[] { ModelNames.Board, ModelNames.Side("blue") })
            AddChild(GD.Load<PackedScene>($"{AssetFolders.Models}{model}.glb").Instantiate());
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
            var withDie = name.StartsWith("dice_") || name.StartsWith("commander_");
            var pawn = withDie ? CreateDie() : CreatePawn(Pawns.GetValueOrDefault(name, PawnTypes.Wolf));
            _name.Text = name;
            if (PawnChanges.TryGetValue(name, out var change))
            {
                pawn.Visible = !change.Appears;
                GetTree().CreateTimer(0.3 + change.Second).Timeout += () => pawn.Visible = change.Appears;
            }
            await WaitAsync(0.3);

            var effect = GD.Load<PackedScene>($"{AssetFolders.Effects}{name}.tscn").Instantiate<Node3D>();
            effect.Position = Tile;
            if (name.StartsWith("dice_")) CreateTween().TweenMethod(Callable.From<float>(t => Roll(pawn, t)), 0f, 1f, 0.9);
            _sound.Stream = GD.Load<AudioStream>($"{AssetFolders.Sounds}{name}.wav");
            _sound.Play();
            AddChild(effect);
            await ToSignal(effect, Node.SignalName.TreeExited);
            pawn.QueueFree();
        }
    }

    private Node3D CreateDie()
    {
        var die = GD.Load<PackedScene>($"{AssetFolders.Models}{ModelNames.Dice}.glb").Instantiate<Node3D>();
        die.Scale = Vector3.One * DieSize;
        die.Position = Tile + new Vector3(0, DieSize / 2, 0);
        AddChild(die);
        return die;
    }

    /// <summary>The same bounces as in a match, so that the sound can be judged.</summary>
    private static void Roll(Node3D die, float t)
    {
        var left = (1 - t) * (1 - t);
        var bounce = Mathf.Abs(Mathf.Cos(t * Mathf.Pi * 2.5f)) * left * 4;
        die.Position = Tile + new Vector3(left * 1.5f, DieSize / 2 + bounce, -left * 2);
        die.Quaternion = new Quaternion(new Vector3(0.6f, 0.2f, 1).Normalized(), left * Mathf.Tau * 2.5f);
        die.Scale = Vector3.One * DieSize;
    }

    private Node3D CreatePawn(PawnTypeId type)
    {
        var pawn = GD.Load<PackedScene>($"{AssetFolders.Models}{ModelNames.PawnBase}.glb").Instantiate<Node3D>();
        var head = GD.Load<PackedScene>($"{AssetFolders.Models}{ModelNames.PawnHead(type)}.glb").Instantiate();
        pawn.FindChild(ModelNames.HeadSocket, owned: false).AddChild(head);
        pawn.Position = Tile;
        AddChild(pawn);
        return pawn;
    }

    private SignalAwaiter WaitAsync(double seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}

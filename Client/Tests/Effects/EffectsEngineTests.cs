using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Tests.Effects;

/// <summary>Checks what the other modules rely on: names from the contracts, and scenes that start and end by themselves.</summary>
internal sealed partial class EffectsEngineTests : EngineTestCase
{
    private const double LongestEffect = 2.5;

    internal static readonly IReadOnlyList<string> EffectSceneNames =
    [
        EffectNames.PawnMove, EffectNames.PawnCapture, EffectNames.PawnLeaveBase, EffectNames.PawnEnterHome, EffectNames.DiceRoll,
        .. Abilities.Mvp.Select(EffectNames.Ability), .. Commanders.Mvp.Select(EffectNames.Commander),
    ];

    [EngineTest]
    public void Effect_scenes_need_no_code()
    {
        foreach (var name in EffectSceneNames)
        {
            var effect = Load(name);
            foreach (var node in Tree(effect))
            {
                Check(node.GetScript().VariantType == Variant.Type.Nil, $"{name}/{node.Name} has a script.");
                Check(node is not CpuParticles3D particles || particles.OneShot, $"{name}/{node.Name} never stops.");
            }
            effect.Free();
        }
    }

    [EngineTest]
    public void Ability_and_commander_scenes_describe_themselves()
    {
        foreach (var name in Abilities.Mvp.Select(EffectNames.Ability).Concat(Commanders.Mvp.Select(EffectNames.Commander)))
        {
            var effect = Load(name);
            Check(effect.GetMeta("moment", -1.0).AsDouble() is >= 0 and < LongestEffect, $"{name} has no key moment.");
            Check(effect.GetMeta("place", "").AsString() is "pawn" or "target" or "both", $"{name} has no place.");
            effect.Free();
        }
    }

    [EngineTest]
    public async Task Effects_play_every_part_and_free_themselves()
    {
        var played = new HashSet<string>();
        var expected = new HashSet<string>();
        var effects = new List<Node3D>();
        foreach (var name in EffectSceneNames)
        {
            var effect = Load(name);
            foreach (var particles in Tree(effect).OfType<CpuParticles3D>())
            {
                var part = $"{name}/{particles.Name}";
                expected.Add(part);
                particles.Finished += () => played.Add(part);
            }
            effects.Add(effect);
            AddChild(effect);
        }

        await ToSignal(GetTree().CreateTimer(LongestEffect + 0.3), SceneTreeTimer.SignalName.Timeout);

        var left = effects.Where(IsInstanceValid).Select(effect => effect.Name.ToString()).ToList();
        Check(left.Count == 0, $"Still in the tree after {LongestEffect} s: {string.Join(", ", left)}.");
        expected.ExceptWith(played);
        Check(expected.Count == 0, $"Did not play to the end: {string.Join(", ", expected)}.");
    }

    [EngineTest]
    public void Every_effect_and_button_has_a_sound()
    {
        foreach (var name in EffectSceneNames.Append(SoundNames.ButtonPress))
        {
            var sound = GD.Load<AudioStreamWav>($"{AssetFolders.Sounds}{name}.wav");
            Check(sound is not null, $"No sound {name}.");
            Check(sound!.GetLength() is > 0.1 and <= LongestEffect, $"{name} lasts {sound.GetLength()} s.");
            Check(sound.LoopMode == AudioStreamWav.LoopModeEnum.Disabled, $"{name} is looped.");
        }
    }

    [EngineTest]
    public void Every_pawn_ability_and_commander_has_an_icon()
    {
        CheckIcons(PawnTypes.Mvp.Select(IconNames.Pawn).Concat(Commanders.Mvp.Select(IconNames.Commander)), 512);
        CheckIcons(Abilities.Mvp.Select(IconNames.Ability), 256);
    }

    private static void CheckIcons(IEnumerable<string> names, int size)
    {
        foreach (var name in names)
        {
            var icon = GD.Load<Texture2D>($"{AssetFolders.Icons}{name}.png");
            Check(icon is not null, $"No icon {name}.");
            Equal(new Vector2(size, size), icon!.GetSize());
            var image = icon.GetImage();
            Check(image.HasMipmaps(), $"{name} has no mipmaps, so it would look jagged when small.");
            Equal(0f, image.GetPixel(0, 0).A);
        }
    }

    private static Node3D Load(string name) => GD.Load<PackedScene>($"{AssetFolders.Effects}{name}.tscn").Instantiate<Node3D>();

    private static IEnumerable<Node> Tree(Node node) => node.GetChildren().SelectMany(Tree).Prepend(node);
}

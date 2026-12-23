using System.Runtime.CompilerServices;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Xunit;

namespace Runepawn.Client.Tests.Effects;

/// <summary>
/// Compares the asset folders with the names in the contracts, without starting Godot.
/// How the effects play is checked by the engine tests in <c>Client/Tests/Effects</c>.
/// </summary>
public sealed class EffectFilesTests
{
    private static readonly string[] Effects =
    [
        EffectNames.PawnMove, EffectNames.PawnCapture, EffectNames.PawnLeaveBase, EffectNames.PawnEnterHome, EffectNames.DiceRoll,
        .. Abilities.All.Select(EffectNames.Ability), .. Commanders.Mvp.Select(EffectNames.Commander),
    ];

    private static readonly string[] Icons =
    [
        .. PawnTypes.All.Select(IconNames.Pawn), .. Abilities.All.Select(IconNames.Ability), .. Commanders.Mvp.Select(IconNames.Commander),
    ];

    [Fact]
    public void Effect_scenes_match_the_contracts() => AssertNames(Effects, AssetFolders.Effects, ".tscn");

    [Fact]
    public void Sounds_match_the_contracts() => AssertNames(Effects.Append(SoundNames.ButtonPress), AssetFolders.Sounds, ".wav");

    [Fact]
    public void Icons_match_the_contracts() => AssertNames(Icons, AssetFolders.Icons, ".png");

    [Fact]
    public void Import_settings_are_committed()
    {
        string[] folders = [AssetFolders.Icons, AssetFolders.Sounds, AssetFolders.Effects + "Textures/"];
        var sources = folders.SelectMany(folder => Directory.GetFiles(PathOf(folder))).Where(file => !file.EndsWith(".import"));

        Assert.All(sources, file => Assert.True(File.Exists(file + ".import"), $"Import the project in Godot and commit {file}.import"));
    }

    private static void AssertNames(IEnumerable<string> expected, string folder, string extension) =>
        Assert.Equal(expected.Order(StringComparer.Ordinal),
            Directory.GetFiles(PathOf(folder), "*" + extension).Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal));

    private static string PathOf(string folder, [CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile)!, "../../../Client", folder["res://".Length..]);
}

using System.Text.Json;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class TextsTests
{
    /// <summary>What a potion can give.</summary>
    private static readonly StatusEffectId[] WaitingEffects = [StatusEffects.Speed, StatusEffects.Shield, StatusEffects.Renewal];

    /// <summary>These keys are put together from values of the contracts, so a new value would show its key to the player.</summary>
    [Theory]
    [InlineData("en")]
    [InlineData("pl")]
    public void Every_value_of_the_contracts_has_a_text(string locale)
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "Client", "project.godot"))) folder = Path.GetDirectoryName(folder)!;
        var texts = JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(Path.Combine(folder, "Client/Modules/MatchView/Translations", locale + ".json")))!;

        var effects = typeof(StatusEffects).GetFields().Select(f => f.GetValue(null)).OfType<StatusEffectId>().ToList();
        Assert.NotEmpty(effects);
        string[] keys =
        [
            .. Enum.GetValues<CaptureCause>().Select(EventPlayer.CaptureText),
            .. Enum.GetValues<AbilityKind>().Select(kind => $"matchview.kind.{kind}"),
            .. effects.Select(effect => $"matchview.card.{effect}"),
            .. effects.Select(effect => $"matchview.effect.{effect}"),
            .. effects.Select(effect => $"matchview.effect.{effect}_text"),
            .. WaitingEffects.Select(EventPlayer.WaitingText),
            .. WaitingEffects.Select(EventPlayer.EffectText),
            .. WaitingEffects.Select(EventPlayer.GivenText),
        ];
        Assert.All(keys, key => Assert.Contains(key, texts.Keys));
    }
}

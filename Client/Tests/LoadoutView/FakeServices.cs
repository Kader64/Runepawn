using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Tests.LoadoutView;

/// <summary>What LoadoutView gets from App, without App and Network.</summary>
internal static class FakeServices
{
    public static ServiceProvider Create(ILoadoutClient client, IScreenNavigator navigator, IEconomyClient? economy = null, IClientEventBus? events = null) => new ServiceCollection()
        .AddSingleton(client)
        .AddSingleton(navigator)
        .AddSingleton(economy ?? new FakeEconomyClient())
        .AddSingleton<ILocalizer, FakeLocalizer>()
        .AddSingleton<IClientEventBus>(events ?? new ClientEventBus(e => GD.PushError(e.ToString())))
        .BuildServiceProvider();

    /// <summary>The pawns added after the MVP, which make the list longer.</summary>
    public static void AddMorePawns(FakeLoadoutClient client)
    {
        client.MorePawns.AddRange(
        [
            FakeLoadoutClient.Pawn(PawnTypes.Inferno, Abilities.EternalFlame, AbilityKind.Passive, null),
            FakeLoadoutClient.Pawn(PawnTypes.SoulCollector, Abilities.SoulHarvest, AbilityKind.Passive, null),
            FakeLoadoutClient.Pawn(PawnTypes.Chivalry, Abilities.Charge, AbilityKind.ActiveTurn, 1),
            FakeLoadoutClient.Pawn(PawnTypes.Famine, Abilities.Starvation, AbilityKind.Home, null),
            FakeLoadoutClient.Pawn(PawnTypes.Siren, Abilities.CallOfTheSea, AbilityKind.Passive, null),
            FakeLoadoutClient.Pawn(PawnTypes.Berserker, Abilities.Rage, AbilityKind.Active, 1),
            FakeLoadoutClient.Pawn(PawnTypes.Snowman, Abilities.Snowball, AbilityKind.Active, null, 5, 4, 3),
            FakeLoadoutClient.Pawn(PawnTypes.Phoenix, Abilities.Rebirth, AbilityKind.Passive, null),
            FakeLoadoutClient.Pawn(PawnTypes.Alchemist, Abilities.Brew, AbilityKind.Active, null, 3),
            FakeLoadoutClient.Pawn(PawnTypes.Shaman, Abilities.AncestralSpirits, AbilityKind.Passive, null),
            FakeLoadoutClient.Pawn(PawnTypes.Chronomancer, Abilities.TurnBackTime, AbilityKind.Active, 1),
            FakeLoadoutClient.Pawn(PawnTypes.Runemage, Abilities.RuneOfProtection, AbilityKind.Active, null, 7),
            FakeLoadoutClient.Pawn(PawnTypes.Cannoneer, Abilities.Cannonball, AbilityKind.ActiveTurn, null, 3),
            FakeLoadoutClient.Pawn(PawnTypes.Boatswain, Abilities.GrapplingHook, AbilityKind.Active, null, 3, 2, 1),
            FakeLoadoutClient.Pawn(PawnTypes.Captain, Abilities.ForwardOrder, AbilityKind.Active, 2),
        ]);
        client.OwnedPawns.AddRange(client.MorePawns.Select(pawn => pawn.Id));
    }

    /// <summary>The sets of the game. Call it with <see cref="AddMorePawns"/>, because the sets contain those pawns.</summary>
    public static void AddSets(FakeLoadoutClient client) => client.Sets.AddRange(
    [
        new(new PawnSetId("mythical"), "set.mythical.name", "#3fae6e", [PawnTypes.Snowman, PawnTypes.Siren, PawnTypes.Inferno, PawnTypes.Phoenix], []),
        new(new PawnSetId("barbarians"), "set.barbarians.name", "#e4505c", [PawnTypes.Wolf, PawnTypes.Berserker, PawnTypes.Shaman], []),
        new(new PawnSetId("mages"), "set.mages.name", "#3f86f5", [PawnTypes.Wizard, PawnTypes.Alchemist, PawnTypes.Chronomancer, PawnTypes.Runemage], []),
        new(new PawnSetId("court"), "set.court.name", "#f2b04a", [PawnTypes.Poisoner, PawnTypes.Jester, PawnTypes.Assassin, PawnTypes.Chivalry], []),
        new(new PawnSetId("doom"), "set.doom.name", "#6b7ea8", [PawnTypes.Famine, PawnTypes.SoulCollector], []),
        new(new PawnSetId("pirates"), "set.pirates.name", "#1f9fa8", [PawnTypes.Trapper, PawnTypes.Cannoneer, PawnTypes.Boatswain, PawnTypes.Captain], []),
    ]);

    private static bool _textsLoaded;

    /// <summary>Gives the texts of the module and of the characters to Godot, once per run.</summary>
    public static void LoadTexts()
    {
        if (_textsLoaded) return;
        _textsLoaded = true;
        foreach (var locale in new[] { "pl", "en" })
        {
            var translation = new Translation { Locale = locale };
            foreach (var folder in new[] { "res://App/Translations", "res://Ui/Translations", "res://Modules/LoadoutView/Translations" })
            {
                var texts = Json.ParseString(FileAccess.GetFileAsString($"{folder}/{locale}.json")).AsGodotDictionary<string, string>();
                foreach (var (key, text) in texts) translation.AddMessage(key, text);
            }
            foreach (var (key, text) in CharacterTexts.Load(locale)) translation.AddMessage(key, text);
            TranslationServer.AddTranslation(translation);
        }
    }
}

internal sealed class FakeLocalizer : ILocalizer
{
    public string Translate(string key, params object[] args) =>
        string.Format(TranslationServer.Translate(key).ToString(), args);
}

internal sealed class FakeNavigator(ScreenId current) : IScreenNavigator
{
    public ScreenId Current { get; private set; } = current;
    public void Show(ScreenId screen) => Current = screen;
    public void MountTab(ScreenId screen, string containerNodePath) => throw new NotSupportedException();
}

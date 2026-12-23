using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>A game mode in the list on the Battle tab.</summary>
/// <param name="Icon">One of <see cref="UiNames"/>.</param>
/// <param name="Mode"><c>null</c> for a mode that is announced but cannot be played yet.</param>
internal sealed record ModeOption(string Icon, string NameKey, string InfoKey, GameMode? Mode)
{
    private const string ComingSoon = "menu.mode.soon";

    public static readonly IReadOnlyList<ModeOption> All =
    [
        new(UiNames.IconDuel, "menu.mode.duel", "menu.mode.duel_info", GameMode.Duel1v1),
        new(UiNames.IconFourPlayers, "menu.mode.four", ComingSoon, null),
        new(UiNames.IconBot, "menu.mode.bots", ComingSoon, null),
    ];
}

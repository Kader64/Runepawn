using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>A game mode in the list on the Battle tab.</summary>
/// <param name="Icon">One of <see cref="UiNames"/>.</param>
internal sealed record ModeOption(string Icon, string NameKey, string InfoKey, GameMode Mode)
{
    public static readonly IReadOnlyList<ModeOption> All =
    [
        new(UiNames.IconDuel, "menu.mode.duel", "menu.mode.duel_info", GameMode.Duel1v1),
        new(UiNames.IconFourPlayers, "menu.mode.four", "menu.mode.four_info", GameMode.FourPlayers),
        new(UiNames.IconFriends, "menu.mode.friends", "menu.mode.friends_info", GameMode.Friends),
        new(UiNames.IconBot, "menu.mode.bots", "menu.mode.bots_info", GameMode.BotMatch),
    ];
}

/// <summary>What the player has chosen to play.</summary>
/// <param name="Bots">Remembered also while another mode is chosen.</param>
internal sealed record ModeChoice(ModeOption Option, int Bots)
{
    public static readonly ModeChoice Default = new(ModeOption.All[0], 1);

    /// <summary>The number of bots says more than the description of the mode.</summary>
    public string InfoKey => Option.Mode == GameMode.BotMatch ? $"menu.mode.bots_{Bots}" : Option.InfoKey;
}

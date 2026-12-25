using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Look of one player's panels. The viewer is always blue, and the others follow in the order of turns: red, green, yellow.</summary>
/// <param name="Panel">One of <see cref="ThemeVariations"/>.</param>
/// <param name="Rim">Of the commander in a circle, one of <see cref="UiNames"/>.</param>
/// <param name="Color">Color of the pawns.</param>
internal sealed record SeatStyle(string Panel, string Rim, Color Color)
{
    private static readonly SeatStyle[] All =
    [
        new(ThemeVariations.OwnPanel, UiNames.PortraitBlue, Palette.Own),
        new(ThemeVariations.EnemyPanel, UiNames.PortraitRed, Palette.Enemy),
        new(ThemeVariations.GreenPanel, UiNames.PortraitGreen, Palette.Green),
        new(ThemeVariations.YellowPanel, UiNames.PortraitYellow, Palette.Yellow),
    ];

    public bool IsOwn => this == All[0];

    /// <summary>The plate of the banner. The viewer's own one belongs to the cards below it, so only its rim is blue.</summary>
    public string Banner => IsOwn ? ThemeVariations.PlayerPanel : Panel;

    public string Avatar => IsOwn ? ThemeVariations.AvatarPanel : ThemeVariations.EnemyAvatarPanel;

    /// <summary>A gold pawn could not be seen on yellow.</summary>
    public string HomeIcon => Panel == ThemeVariations.YellowPanel ? UiNames.IconPawnHomeLight : UiNames.IconPawnHome;

    public static SeatStyle Of(int seat, int viewerSeat, int players) => All[(seat - viewerSeat + players) % players];
}

/// <summary>A player as the panels show them.</summary>
internal sealed record SeatInfo(string Name, bool IsBot, SeatStyle Style);

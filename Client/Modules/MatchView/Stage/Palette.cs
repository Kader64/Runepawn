using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// Colors of the match. The viewer is always blue, whichever seat they have. The others are red, green and yellow in turn order after them.
/// </summary>
internal static class Palette
{
    public static readonly Color Own = new("2f7bf0");
    public static readonly Color Enemy = new("dc3545");
    /// <summary>The second and the third opponent in a match of more than two.</summary>
    public static readonly Color Green = new("2fa564");
    public static readonly Color Yellow = new("f0ac2e");
    public static readonly Color Gold = new("ffd166");
    /// <summary>Marks of possible moves. No tile of the board has this color.</summary>
    public static readonly Color Move = new("4dff7c");
    /// <summary>As <see cref="Move"/>, for leaving the start base. Lighter than the blue of the viewer, whose base it is seen on.</summary>
    public static readonly Color Leave = new("28cdf2");
    /// <summary>The light over the board, and over the die next to the player's banner.</summary>
    public static readonly Color AmbientLight = new("d9d6f5"), Sun = new("fff1d8");

    /// <summary>Marks of pawns whose ability can be used, as on their cards.</summary>
    public static readonly Color Use = new("ffb52e");
    public static readonly Color Target = new("ff5a4f");
    public static readonly Color Poison = new("7bd957");
    public static readonly Color Magic = new("b388ff");
    /// <summary>Title of a lost match.</summary>
    public static readonly Color Lavender = new("d5c8ee");

    /// <summary>Color of the counter above a pawn. Every effect has one color everywhere, see <c>Docs/effect-dictionary.md</c>.</summary>
    public static Color Effect(StatusEffectId effect) =>
        effect == StatusEffects.Stunned ? new Color("e0a010")
        : effect == StatusEffects.Shield ? new Color("6fd0ff")
        : effect == StatusEffects.Bleeding ? new Color("ff3b30")
        : effect == StatusEffects.Poison ? Poison
        : effect == StatusEffects.ExtraRoll ? new Color("ff6ec7")
        : effect == StatusEffects.Slowed ? new Color("ff9a3c")
        : UiColors.Cream;

    /// <summary>In a duel.</summary>
    public static Color Player(bool own) => own ? Own : Enemy;

    public static Color Player(int seat, int viewerSeat, int players) => TurnsAfter(seat, viewerSeat, players) switch
    {
        0 => Own,
        1 => Enemy,
        2 => Green,
        _ => Yellow,
    };

    /// <summary>Name of the side of the board with the color of this player.</summary>
    public static string Side(int seat, int viewerSeat, int players) => TurnsAfter(seat, viewerSeat, players) switch
    {
        0 => "blue",
        1 => "red",
        2 => "green",
        _ => "yellow",
    };

    /// <summary>How many turns after the viewer this player has theirs, when all are playing.</summary>
    public static int TurnsAfter(int seat, int viewerSeat, int players) => (seat - viewerSeat + players) % players;
}

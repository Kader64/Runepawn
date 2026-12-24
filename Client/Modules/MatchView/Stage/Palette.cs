using Godot;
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
    public static readonly Color Target = new("ff5a4f");
    public static readonly Color Poison = new("7bd957");
    public static readonly Color Magic = new("b388ff");
    /// <summary>Titles and results in the panels.</summary>
    public static readonly Color Amber = new("ffc85c");
    /// <summary>Things to be careful about, e.g. an ability that uses the turn.</summary>
    public static readonly Color Coral = new("ffab94");
    /// <summary>A warning about something that cannot be undone.</summary>
    public static readonly Color Danger = new("ff7a78");
    /// <summary>Less important texts.</summary>
    public static readonly Color Pale = new("e6daf5");
    public static readonly Color Cream = new("faeed6");
    /// <summary>Title of a lost match.</summary>
    public static readonly Color Lavender = new("d5c8ee");
    public static readonly Color Night = new("211633");

    /// <summary>Color of the counter above a pawn. Every effect has one color everywhere, see <c>Docs/effect-dictionary.md</c>.</summary>
    public static Color Effect(StatusEffectId effect) =>
        effect == StatusEffects.Burning ? new Color("ff9d3b")
        : effect == StatusEffects.Stunned ? new Color("e0a010")
        : effect == StatusEffects.Shield ? new Color("6fd0ff")
        : effect == StatusEffects.Rage ? new Color("ff3b30")
        : effect == StatusEffects.Poison ? Poison
        : Cream;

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

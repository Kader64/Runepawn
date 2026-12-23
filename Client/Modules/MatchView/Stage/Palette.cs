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
    public static readonly Color SecondEnemy = new("2fa84f");
    public static readonly Color ThirdEnemy = new("f2b01e");
    /// <summary>Side of the board where nobody plays.</summary>
    public static readonly Color Nobody = new("454b60");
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
    public static readonly Color Cream = new("faeed6");
    /// <summary>Title of a lost match.</summary>
    public static readonly Color Lavender = new("d5c8ee");
    public static readonly Color Night = new("211633");

    /// <summary>Color of the counter above a pawn.</summary>
    public static Color Effect(StatusEffectId effect) =>
        effect == StatusEffects.Burning ? new Color("ff9d3b")
        : effect == StatusEffects.Stunned ? Gold
        : Poison;

    /// <summary>In a duel.</summary>
    public static Color Player(bool own) => own ? Own : Enemy;

    public static Color Player(int seat, int viewerSeat, int players) => TurnsAfter(seat, viewerSeat, players) switch
    {
        0 => Own,
        1 => Enemy,
        2 => SecondEnemy,
        _ => ThirdEnemy,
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

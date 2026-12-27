using Godot;

namespace Runepawn.Client.Ui;

/// <summary>
/// The colors that more than one component or screen sets in code. The theme has the colors of the labels, buttons and panels, and
/// <c>Docs/ui-style.md</c> says what each color means. Colors of the board, the players and the effects are in the match.
/// </summary>
internal static class UiColors
{
    /// <summary>Around everything.</summary>
    public static readonly Color Outline = new("1b1133");
    /// <summary>Normal text on dark parts.</summary>
    public static readonly Color Cream = new("faeed6");
    /// <summary>Less important texts.</summary>
    public static readonly Color Pale = new("e6daf5");
    /// <summary>What is not chosen or not there yet.</summary>
    public static readonly Color Quiet = new("cdbfe6");
    /// <summary>Titles, names of abilities and lines.</summary>
    public static readonly Color Amber = new("ffc85c");
    /// <summary>Things to be careful about, e.g. an ability that uses the turn.</summary>
    public static readonly Color Coral = new("ffab94");
    /// <summary>A warning: something cannot be undone, or the time is almost up.</summary>
    public static readonly Color Danger = new("ff7a78");
    /// <summary>The ribbons of what belongs to no set: the offers of the day and the commanders.</summary>
    public static readonly Color Ember = new("f0744a");
    /// <summary>On the cream of a price: what is no longer valid.</summary>
    public static readonly Color Faded = new("8a6a5a");
    /// <summary>The empty part of a bar.</summary>
    public static readonly Color Track = new("150c28");
    /// <summary>The part of a bar that is not the most important one.</summary>
    public static readonly Color Violet = new("7a59b3");
    /// <summary>Laid over a picture that cannot be used now.</summary>
    public static readonly Color Dimmed = new("807a8f");
    /// <summary>The lower end of the tab bar, for what lies under it.</summary>
    public static readonly Color BarEnd = new("1f1338");
    /// <summary>The outline of texts over the board.</summary>
    public static readonly Color Night = new("211633");
    /// <summary>Covers the screen behind a window.</summary>
    public static readonly Color Shade = new(0.063f, 0.031f, 0.125f, 0.74f);
}

namespace Runepawn.Client.Ui;

/// <summary>
/// The distances of the whole interface, in units of the 1080 wide viewport. They are explained in <c>Docs/ui-style.md</c>.
/// Every component and screen takes its margins and gaps from here, so one change reaches all of them.
/// </summary>
internal static class Spacing
{
    /// <summary>Between small things of one kind, e.g. filters, the gems of an ability or the cards of a match.</summary>
    public const int Small = 8;
    /// <summary>Between a thing and what belongs to it, e.g. an icon and its text, or a card and its price.</summary>
    public const int Label = 16;
    /// <summary>Between the parts of one section, and between things in a row.</summary>
    public const int Parts = 24;
    /// <summary>Between things in a row that do not belong together, e.g. two tags, or the name of a section and its line.</summary>
    public const int Loose = 40;

    /// <summary>Between two sections, and between the bar of a screen and its content.</summary>
    public const int Sections = 72;

    /// <summary>From the side of the screen to its content.</summary>
    public const int ScreenEdge = 24;
    /// <summary>What the edges leave for the content of a screen.</summary>
    public const int ScreenContent = 1032;

    public const int WindowWidth = 960;
    /// <summary>What the edges of a window, 48 on both sides, leave for its content.</summary>
    public const int WindowContent = 864;
    /// <summary>Between the title of a window and the line below it. The line of text adds its own empty space.</summary>
    public const int WindowTitle = 8;

    /// <summary>Height of a button in a window.</summary>
    public const int WindowButton = 144;
}

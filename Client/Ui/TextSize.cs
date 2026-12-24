namespace Runepawn.Client.Ui;

/// <summary>
/// All sizes of text, from <c>Docs/ui-style.md</c>. A label takes its size from the theme, and only another size from this list where it
/// needs one. A test compares the scenes and the code with this list.
/// </summary>
internal static class TextSize
{
    /// <summary>Filters and an old price.</summary>
    public const int Small = 38;
    /// <summary>Notes, and names on plates.</summary>
    public const int Note = 40;
    public const int Text = 44;
    /// <summary>A usual button, and sentences that stand alone in a window.</summary>
    public const int Button = 52;
    public const int Subheading = 54;
    /// <summary>The main button of a row, the name of a block or of an ability.</summary>
    public const int Strong = 60;
    public const int Heading = 76;
    /// <summary>The title of a window.</summary>
    public const int Window = 84;
    /// <summary>The title in the bar of a screen, and the large button of a window.</summary>
    public const int LargeButton = 96, Screen = 96;
    /// <summary>The button that starts a match.</summary>
    public const int Play = 104;
    /// <summary>A title over the whole screen.</summary>
    public const int Title = 112;
    /// <summary>The result of a match.</summary>
    public const int Place = 160, Result = 200;
}

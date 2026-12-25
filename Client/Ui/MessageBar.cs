using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

internal enum MessageTone
{
    /// <summary>What the player has to do now. It stays until it is done.</summary>
    Decision,
    /// <summary>What has happened. It disappears by itself.</summary>
    News,
    /// <summary>Something is wrong. It stays until it is over.</summary>
    Problem,
}

/// <param name="Detail">Adds something to the title, and never lists what else can be done.</param>
internal sealed record BarMessage(string Title, string Detail = "", MessageTone Tone = MessageTone.News);

/// <summary>
/// The only place for messages over a game: a ribbon with a title and at most one more line. The color says what kind it is.
/// It has only the lower gold line. The screen draws the upper one as <see cref="UpperLine"/>, so it can write something into it.
/// </summary>
internal sealed partial class MessageBar : PanelContainer
{
    public const int Height = 184;
    /// <summary>On a short screen, where both texts stand in one line.</summary>
    public const int LowHeight = 120;
    /// <summary>Of the gold lines above and below the texts, inside the height.</summary>
    public const int LineHeight = 4;
    /// <summary>Around the first of two lines, so there is as much space below the round as between the lines and below them.</summary>
    private const int AboveTitle = 8, BelowTitle = 4;
    private const float FadeSeconds = 0.2f;
    /// <summary>Between the two texts on a short screen.</summary>
    private const string Separator = "  ·  ";

    private readonly Label _title = Look.Plain("", ThemeVariations.SubheadingLabel, default, TextSize.Strong, HorizontalAlignment.Center);
    private readonly Label _detail = Look.Plain("", "", default, TextSize.Note, HorizontalAlignment.Center);
    private bool _isLow;
    private float _sides;
    private Tween? _fade;

    public MessageBar()
    {
        ThemeTypeVariation = ThemeVariations.MessageBarPanel;
        MouseFilter = MouseFilterEnum.Ignore;
        Modulate = Colors.Transparent;
        var lines = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        // The lines of the font have much empty space, which would make the bar higher.
        lines.AddThemeConstantOverride("separation", -Spacing.Label);
        AddChild(lines);
        foreach (var label in new[] { _title, _detail })
        {
            label.AddThemeConstantOverride("line_spacing", 0);
            // The font has more room above and below its letters than two lines leave.
            label.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
            lines.AddChild(label);
        }
    }

    /// <summary>Drawn by the screen. It appears and disappears together with the bar.</summary>
    public required Control UpperLine { get; init; }

    /// <summary><c>null</c> while nothing is said.</summary>
    public BarMessage? Shown { get; private set; }

    public bool IsLow
    {
        get => _isLow;
        set
        {
            if (_isLow == value) return;
            _isLow = value;
            Write();
        }
    }

    /// <summary>What buttons on the bar take on each side. The texts stay in the middle, so they leave the same on both.</summary>
    public float Sides
    {
        get => _sides;
        set
        {
            if (_sides == value) return;
            _sides = value;
            Write();
        }
    }

    public override void _Ready()
    {
        UpperLine.Modulate = Modulate;
        Resized += Write;
        Write();
    }

    /// <param name="message"><c>null</c> takes the bar away.</param>
    public void Show(BarMessage? message)
    {
        if (message == Shown) return;
        var wasVisible = Shown is not null;
        Shown = message;
        if (message is not null) Write();
        if (wasVisible == message is not null) return;
        _fade?.Kill();
        _fade = CreateTween().SetParallel();
        foreach (var part in new[] { this, UpperLine }) _fade.TweenProperty(part, "modulate:a", message is null ? 0f : 1f, FadeSeconds);
    }

    private void Write()
    {
        if (Shown is not { } message || !IsInsideTree()) return;
        _title.Text = _isLow && message.Detail != "" ? message.Title + Separator + message.Detail : message.Title;
        (_detail.Text, _detail.Visible) = (message.Detail, !_isLow && message.Detail != "");
        _title.AddThemeStyleboxOverride("normal", _detail.Visible ? new StyleBoxEmpty { ContentMarginTop = AboveTitle, ContentMarginBottom = BelowTitle } : new StyleBoxEmpty());
        _title.AddThemeColorOverride("font_color", message.Tone switch
        {
            MessageTone.Decision => UiColors.Amber,
            MessageTone.Problem => UiColors.Coral,
            _ => UiColors.Cream,
        });
        var room = Spacing.ScreenContent - 2 * _sides;
        Look.Fit(_title, TextSize.Strong, room);
        Look.Fit(_detail, TextSize.Note, room);
    }
}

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

/// <summary>The only place for messages over a game: a ribbon with a title and at most one more line. The color says what kind it is.</summary>
internal sealed partial class MessageBar : PanelContainer
{
    public const int Height = 136;
    /// <summary>On a short screen, where both texts stand in one line.</summary>
    public const int LowHeight = 80;
    private const float FadeSeconds = 0.2f;
    /// <summary>Between the two texts on a short screen.</summary>
    private const string Separator = "  ·  ";

    private readonly Label _title = Look.Plain("", ThemeVariations.SubheadingLabel, default, TextSize.Strong, HorizontalAlignment.Center);
    private readonly Label _detail = Look.Plain("", "", default, TextSize.Note, HorizontalAlignment.Center);
    private bool _isLow;
    private Tween? _fade;

    public MessageBar()
    {
        ThemeTypeVariation = ThemeVariations.MessageBarPanel;
        MouseFilter = MouseFilterEnum.Ignore;
        Modulate = Colors.Transparent;
        var lines = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        // The lines of the font have much empty space, which would make the bar higher.
        lines.AddThemeConstantOverride("separation", -Spacing.Parts);
        AddChild(lines);
        foreach (var label in new[] { _title, _detail })
        {
            label.AddThemeConstantOverride("line_spacing", 0);
            // The font has more room above and below its letters than two lines leave.
            label.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
            lines.AddChild(label);
        }
    }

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

    public override void _Ready()
    {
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
        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate:a", message is null ? 0f : 1f, FadeSeconds);
    }

    private void Write()
    {
        if (Shown is not { } message || !IsInsideTree()) return;
        _title.Text = _isLow && message.Detail != "" ? message.Title + Separator + message.Detail : message.Title;
        (_detail.Text, _detail.Visible) = (message.Detail, !_isLow && message.Detail != "");
        _title.AddThemeColorOverride("font_color", message.Tone switch
        {
            MessageTone.Decision => UiColors.Amber,
            MessageTone.Problem => UiColors.Coral,
            _ => UiColors.Cream,
        });
        Look.Fit(_title, TextSize.Strong, Spacing.ScreenContent);
        Look.Fit(_detail, TextSize.Note, Spacing.ScreenContent);
    }
}

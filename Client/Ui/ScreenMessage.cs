using Godot;
using Runepawn.Contracts.Assets;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.Ui;

/// <summary>Stands in the middle of a screen until its content is loaded, and after an error offers to try again.</summary>
internal sealed partial class ScreenMessage : VBoxContainer
{
    private const float SideEdge = 80;

    private readonly Label _text = new()
    {
        Name = "Text", ThemeTypeVariation = ThemeVariations.SubheadingLabel, HorizontalAlignment = HorizontalAlignment.Center,
        AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore,
    };
    private readonly Button _retry = new()
    {
        Name = "Retry", Text = "ui.retry", ThemeTypeVariation = ThemeVariations.PrimaryButton, SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
        CustomMinimumSize = new Vector2(0, 160), Visible = false,
    };

    /// <summary>Key of the text shown while the screen loads.</summary>
    [Export] public string LoadingText { get; set; } = "";

    public event Action? RetryPressed;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Alignment = AlignmentMode.Center;
        AddThemeConstantOverride("separation", Spacing.Parts);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (OffsetLeft, OffsetRight) = (SideEdge, -SideEdge);
        _text.Text = LoadingText;
        AddChild(_text);
        AddChild(_retry);
        _retry.Pressed += () => RetryPressed?.Invoke();
    }

    /// <param name="error"><c>null</c> while the screen still loads.</param>
    public void Show(bool isLoaded, Error? error)
    {
        Visible = !isLoaded;
        _text.Text = error is null ? LoadingText : "error." + error.Code;
        _retry.Visible = error is not null;
    }
}

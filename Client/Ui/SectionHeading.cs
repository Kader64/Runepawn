using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>The name of a section on the left, and the line with gems after it.</summary>
internal sealed partial class SectionHeading : HBoxContainer
{
    /// <summary>Key of the name.</summary>
    [Export] public string Text { get; set; } = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", Spacing.Loose);
        AddChild(new Label { Text = Text, ThemeTypeVariation = ThemeVariations.HeadingLabel, MouseFilter = MouseFilterEnum.Ignore });
        var line = Look.Picture(Look.Ui(UiNames.Ornament), default);
        line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(line);
    }
}

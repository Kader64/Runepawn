using Godot;

namespace Runepawn.Client.Ui;

/// <summary>The button on the right of a <see cref="ScreenHeader"/>, e.g. to go back. It places itself there, so it stands the same on every screen.</summary>
internal sealed partial class HeaderButton : TouchButton
{
    private const float Width = 216;
    /// <summary>The lowest button with a text of the usual size. A lower one would grow downwards and no longer stand next to the title.</summary>
    private const float Height = 112;
    /// <summary>Puts the letters of the button at the middle of the letters of the title.</summary>
    private const float Top = Spacing.Small;

    /// <summary>What is missing above, up to the edge of the screen, is added below.</summary>
    public override Rect2 TouchArea
    {
        get
        {
            var area = base.TouchArea;
            return new Rect2(area.Position.X, Math.Max(area.Position.Y, -Top), area.Size);
        }
    }

    public override void _Ready()
    {
        FocusMode = FocusModeEnum.None;
        SetAnchorsPreset(LayoutPreset.CenterTop);
        (OffsetLeft, OffsetTop) = (Spacing.ScreenContent / 2f - Width, Top);
        (OffsetRight, OffsetBottom) = (Spacing.ScreenContent / 2f, Top + Height);
    }
}

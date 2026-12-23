using Godot;

namespace Runepawn.Client.Menu;

/// <summary>Picture behind a whole page. Also covers the strips next to the camera and the navigation bar, which screens leave free.</summary>
internal sealed partial class ScreenBackground : TextureRect
{
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCovered;
        GetParent<Control>().Resized += Cover;
        GetViewport().SizeChanged += Cover;
        Cover();
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Cover;

    private void Cover()
    {
        var parent = GetParent<Control>();
        // Pages move sideways, so only their vertical position on the screen counts.
        Position = new Vector2(0, -parent.GlobalPosition.Y);
        Size = new Vector2(parent.Size.X, GetViewportRect().Size.Y);
    }
}

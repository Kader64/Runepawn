using Godot;

namespace Runepawn.Client.Menu;

/// <summary>Picture behind a whole page.</summary>
internal sealed partial class ScreenBackground : TextureRect
{
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCovered;
        WholeScreen.Cover(this);
    }
}

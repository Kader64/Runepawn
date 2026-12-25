using Godot;

namespace Runepawn.Client.Ui;

/// <summary>Picture behind a whole page.</summary>
internal sealed partial class ScreenBackground : TextureRect
{
    /// <summary>Behind a page that moves sideways, e.g. a tab of the menu.</summary>
    [Export] public bool MovesWithPage { get; set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCovered;
        WholeScreen.Cover(this, MovesWithPage);
    }
}

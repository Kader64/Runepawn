using Godot;

namespace Runepawn.Client.Menu;

/// <summary>Makes backgrounds also cover the strips next to the camera and the navigation bar, which screens leave free.</summary>
internal static class WholeScreen
{
    public static void Cover(Control background)
    {
        var parent = background.GetParent<Control>();
        var viewport = background.GetViewport();
        background.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        parent.ItemRectChanged += Fit;
        viewport.SizeChanged += Fit;
        background.TreeExiting += () =>
        {
            parent.ItemRectChanged -= Fit;
            viewport.SizeChanged -= Fit;
        };
        Fit();

        void Fit()
        {
            var screen = background.GetViewportRect().Size;
            // Pages move sideways, so only their vertical position on the screen counts.
            var isPage = parent.GetParent() is TabPager;
            // The size first, because it can move a control that grows in both directions.
            background.Size = new Vector2(isPage ? parent.Size.X : screen.X, screen.Y);
            background.Position = new Vector2(isPage ? 0 : -parent.GlobalPosition.X, -parent.GlobalPosition.Y);
        }
    }
}

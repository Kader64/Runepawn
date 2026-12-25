using Godot;

namespace Runepawn.Client.Ui;

/// <summary>Makes backgrounds also cover the strips next to the camera and the navigation bar, which screens leave free.</summary>
internal static class WholeScreen
{
    /// <param name="movesWithPage">The parent is a page that moves sideways, so only its vertical position on the screen counts.</param>
    public static void Cover(Control background, bool movesWithPage = false)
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
            // The size first, because it can move a control that grows in both directions.
            background.Size = new Vector2(movesWithPage ? parent.Size.X : screen.X, screen.Y);
            background.Position = new Vector2(movesWithPage ? 0 : -parent.GlobalPosition.X, -parent.GlobalPosition.Y);
        }
    }
}

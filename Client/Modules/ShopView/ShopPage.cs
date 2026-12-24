using Godot;
using Runepawn.Client.Ui;

namespace Runepawn.Client.ShopView;

/// <summary>The sections of the shop, with the wall over the whole width behind them.</summary>
internal sealed partial class ShopPage : SpringPage
{
    public const float ColumnWidth = 1032;

    private readonly Wall _wall = new() { Name = "Wall" };

    public ShopPage() => (Top, Bottom) = (40, 72);

    public override void _Ready() => AddChild(_wall, @internal: InternalMode.Front);

    protected override void Arrange()
    {
        // The wall reaches further than the list can be pulled.
        FitChildInRect(_wall, new Rect2(0, Shift - SpringScroll.Reach, Size.X, Size.Y + SpringScroll.Reach * 2));
        base.Arrange();
    }
}

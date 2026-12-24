using Godot;

namespace Runepawn.Client.ShopView;

/// <summary>What <see cref="SpringScroll"/> scrolls: the wall over the whole width and a column of the sections in its middle.</summary>
internal sealed partial class ShopPage : Container
{
    public const float ColumnWidth = 1032;
    public const float Top = 40;
    /// <summary>Wall below the last row.</summary>
    public const float Bottom = 72;

    private readonly Wall _wall = new() { Name = "Wall" };
    private float _shift;

    public ShopPage() => MouseFilter = MouseFilterEnum.Pass;

    /// <summary>Moves everything without changing the length of the list.</summary>
    public float Shift
    {
        get => _shift;
        set
        {
            _shift = value;
            Arrange();
        }
    }

    private Control Column => GetNode<Control>("%Column");

    public override void _Ready() => AddChild(_wall, @internal: InternalMode.Front);

    public override Vector2 _GetMinimumSize() => IsNodeReady() ? new Vector2(ColumnWidth, Column.GetCombinedMinimumSize().Y + Top + Bottom) : default;

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren && IsNodeReady()) Arrange();
    }

    private void Arrange()
    {
        // The wall reaches further than the list can be pulled.
        FitChildInRect(_wall, new Rect2(0, _shift - SpringScroll.Reach, Size.X, Size.Y + SpringScroll.Reach * 2));
        FitChildInRect(Column, new Rect2((Size.X - ColumnWidth) / 2, _shift + Top, ColumnWidth, Column.GetCombinedMinimumSize().Y));
    }
}

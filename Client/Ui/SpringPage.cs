using Godot;

namespace Runepawn.Client.Ui;

/// <summary>What <see cref="SpringScroll"/> scrolls: a column in the middle of the width.</summary>
internal partial class SpringPage : Container
{
    private float _shift;

    public SpringPage() => MouseFilter = MouseFilterEnum.Pass;

    /// <summary>Free space above and below the column.</summary>
    [Export] public float Top { get; set; }
    [Export] public float Bottom { get; set; }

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

    public override Vector2 _GetMinimumSize() => IsNodeReady() ? Column.GetCombinedMinimumSize() + new Vector2(0, Top + Bottom) : default;

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren && IsNodeReady()) Arrange();
    }

    protected virtual void Arrange()
    {
        var size = Column.GetCombinedMinimumSize();
        FitChildInRect(Column, new Rect2((Size.X - size.X) / 2, Shift + Top, size));
    }
}

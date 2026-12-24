using Godot;

namespace Runepawn.Client.ShopView;

/// <summary>
/// A vertical list that ends without an edge: the wall goes on, the finger can pull the list a little beyond its first or last row,
/// and when the finger leaves, the list springs back.
/// </summary>
internal sealed partial class SpringScroll : ScrollContainer
{
    private const float Threshold = 24;
    /// <summary>The list never moves further than this, however far the finger goes.</summary>
    public const float Reach = 260;
    /// <summary>Part of the first units of a pull that the list follows.</summary>
    private const float Stiffness = 0.55f;
    private const float SpringSeconds = 0.35f;

    private enum Touch { None, Undecided, Dragging }

    private Touch _touch;
    private Vector2 _start;
    private int _startScroll;
    private ShopPage _page = null!;
    private Tween? _spring;

    /// <summary>How far the list is pulled now. Positive below the last row.</summary>
    public float Pull { get; private set; }

    private int End => (int)Math.Max(0, GetVScrollBar().MaxValue - GetVScrollBar().Page);

    public override void _Ready() => _page = GetNode<ShopPage>("%Page");

    // On a phone Godot turns the first finger into mouse events, so one path serves both.
    public override void _Input(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                if (!IsVisibleInTree() || !GetGlobalRect().HasPoint(press.Position)) break;
                _spring?.Kill();
                (_touch, _start, _startScroll) = (Touch.Undecided, press.Position, ScrollVertical);
                break;
            case InputEventMouseMotion motion when _touch != Touch.None:
                OnMove(motion.Position - _start);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }:
                _touch = Touch.None;
                Release();
                break;
        }
    }

    /// <summary>Part of the finger's way beyond the end that the list follows: less and less, and never more than <see cref="Reach"/>.</summary>
    public static float Follow(float beyond) =>
        Math.Sign(beyond) * Reach * (1 - 1 / (Math.Abs(beyond) * Stiffness / Reach + 1));

    private void OnMove(Vector2 moved)
    {
        if (_touch == Touch.Undecided)
        {
            if (moved.Length() < Threshold) return;
            // A sideways movement changes the tab.
            _touch = Math.Abs(moved.X) >= Math.Abs(moved.Y) ? Touch.None : Touch.Dragging;
            if (_touch == Touch.None) return;
        }

        var wanted = _startScroll - moved.Y;
        var beyond = wanted - Math.Clamp(wanted, 0, End);
        // The list has to be at that end, which it is not when the finger went there faster than the list.
        if (beyond > 0 && ScrollVertical < End - 1 || beyond < 0 && ScrollVertical > 1) beyond = 0;
        SetPull(Follow(beyond));
    }

    private void Release()
    {
        if (Pull == 0) return;
        _spring?.Kill();
        _spring = CreateTween();
        _spring.TweenMethod(Callable.From<float>(SetPull), Pull, 0f, SpringSeconds).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    private void SetPull(float pull)
    {
        if (pull == Pull) return;
        Pull = pull;
        _page.Shift = -pull;
    }
}

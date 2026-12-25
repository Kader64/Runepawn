using Godot;

namespace Runepawn.Client.Ui;

/// <summary>
/// A vertical list that ends without an edge: its background goes on, the finger can pull the list a little beyond its first or last row,
/// and when the finger leaves, the list springs back. A finger moves either this list or what lies sideways, such as a row in it, never both.
/// </summary>
internal sealed partial class SpringScroll : ScrollContainer
{
    /// <summary>The list never moves further than this, however far the finger goes.</summary>
    public const float Reach = 260;
    /// <summary>Part of the first units of a pull that the list follows.</summary>
    private const float Stiffness = 0.55f;
    private const float SpringSeconds = 0.35f;

    private enum Touch { None, Undecided, Dragging, Sideways }

    private Touch _touch;
    private Vector2 _start;
    private int _startScroll;
    private SpringPage _page = null!;
    private Tween? _spring;

    /// <summary>How far the list is pulled now. Positive below the last row.</summary>
    public float Pull { get; private set; }

    private int End => (int)Math.Max(0, GetVScrollBar().MaxValue - GetVScrollBar().Page);

    public override void _Ready() => _page = GetChild<SpringPage>(0);

    // On a phone Godot turns the first finger into mouse events, so one path serves both.
    public override void _Input(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                _touch = Touch.None;
                if (!IsVisibleInTree() || !GetGlobalRect().HasPoint(press.Position)) break;
                _spring?.Kill();
                (_touch, _start, _startScroll) = (Touch.Undecided, press.Position, ScrollVertical);
                break;
            case InputEventScreenDrag drag:
                // Scrolling itself listens to this event, which comes to it after this method.
                if (drag.Index == 0 && _touch != Touch.None) Decide(drag.Position - _start);
                drag.Relative = OneWay(drag);
                break;
            case InputEventMouseMotion motion when _touch != Touch.None:
                OnMove(motion.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }:
                // Pages that take a sideways swipe release the pressed button while the finger is still down. The list has to stand still
                // until the next touch, not only until this release.
                if (_touch != Touch.Sideways) _touch = Touch.None;
                Release();
                break;
        }
    }

    /// <summary>Part of the finger's way beyond the end that the list follows: less and less, and never more than <see cref="Reach"/>.</summary>
    public static float Follow(float beyond) =>
        Math.Sign(beyond) * Reach * (1 - 1 / (Math.Abs(beyond) * Stiffness / Reach + 1));

    private void Decide(Vector2 moved)
    {
        if (_touch != Touch.Undecided || !Swipe.IsDecided(moved)) return;
        _touch = Swipe.IsSideways(moved) ? Touch.Sideways : Touch.Dragging;
        // The list has not moved until now, so the finger pulls it from here.
        _start += moved;
    }

    /// <summary>What is left of the movement. Only the first finger scrolls.</summary>
    private Vector2 OneWay(InputEventScreenDrag drag) => (drag.Index, _touch) switch
    {
        (not 0, _) => Vector2.Zero,
        (_, Touch.Dragging) => new Vector2(0, drag.Relative.Y),
        // Nothing moves before the direction is known.
        (_, Touch.Undecided) => Vector2.Zero,
        (_, Touch.Sideways) => new Vector2(drag.Relative.X, 0),
        _ => drag.Relative,
    };

    private void OnMove(Vector2 position)
    {
        Decide(position - _start);
        if (_touch != Touch.Dragging) return;

        var wanted = _startScroll - (position.Y - _start.Y);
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

using Godot;

namespace Runepawn.Client.Menu;

/// <summary>
/// Shows its children side by side, one per page, and moves between them with a horizontal swipe.
/// Input is read before the controls get it, so a swipe also works when it starts on a button.
/// </summary>
internal sealed partial class TabPager : Control
{
    /// <summary>Movement in pixels after which a touch becomes a swipe or a vertical scroll.</summary>
    private const float Threshold = 24;
    private const float PageShareToTurn = 0.25f;
    private const float FlickSpeed = 1100;
    private const float SlideSeconds = 0.25f;

    private enum Touch { None, Undecided, Swiping }

    private Touch _touch;
    private Vector2 _start;
    private float _startOffset;
    private float _speed;
    private ulong _lastMove;
    private float _offset;
    private bool _cancellingPress;
    private Tween? _slide;

    public event Action<int>? PageChanged;

    public int Page { get; private set; } = -1;
    public bool SwipeEnabled { get; set; } = true;

    /// <summary>Position in pages, e.g. 0.5 halfway between the first two.</summary>
    private float Offset
    {
        get => _offset;
        set
        {
            _offset = value;
            Arrange();
        }
    }

    public override void _Ready()
    {
        Resized += Arrange;
        Arrange();
    }

    public void GoTo(int page, bool animate = true)
    {
        page = Math.Clamp(page, 0, GetChildCount() - 1);
        _slide?.Kill();
        if (animate && !Mathf.IsEqualApprox(Offset, page))
        {
            _slide = CreateTween();
            _slide.TweenMethod(Callable.From<float>(value => Offset = value), Offset, (float)page, SlideSeconds)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        }
        else
        {
            Offset = page;
        }

        if (page == Page) return;
        Page = page;
        PageChanged?.Invoke(page);
    }

    // On a phone Godot turns the first finger into mouse events, so one path serves both.
    public override void _Input(InputEvent input)
    {
        if (_cancellingPress) return;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                if (SwipeEnabled && IsVisibleInTree() && GetGlobalRect().HasPoint(press.Position) && !IsOnSideways(this, press.Position))
                    (_touch, _start, _speed) = (Touch.Undecided, press.Position, 0);
                break;
            case InputEventMouseMotion motion when _touch != Touch.None:
                OnMove(motion.Position, motion.Relative.X);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }:
                if (_touch == Touch.Swiping)
                {
                    GetViewport().SetInputAsHandled();
                    Settle();
                }
                _touch = Touch.None;
                break;
        }
    }

    private void OnMove(Vector2 position, float step)
    {
        if (!SwipeEnabled)
        {
            if (_touch == Touch.Swiping) GoTo(Page);
            _touch = Touch.None;
            return;
        }

        var moved = position - _start;
        if (_touch == Touch.Undecided)
        {
            if (moved.Length() < Threshold) return;
            if (Math.Abs(moved.X) < Math.Abs(moved.Y) * 1.3f)
            {
                _touch = Touch.None;
                return;
            }

            _touch = Touch.Swiping;
            _slide?.Kill();
            _start = position;
            _startOffset = Offset;
            _lastMove = Time.GetTicksUsec();
            CancelPress();
            moved = Vector2.Zero;
        }

        var now = Time.GetTicksUsec();
        var seconds = Math.Max((now - _lastMove) / 1e6f, 0.001f);
        _lastMove = now;
        _speed = Mathf.Lerp(_speed, step / seconds, 0.4f);

        // Beyond the first and last page the content follows the finger only a little.
        var offset = _startOffset - moved.X / Math.Max(Size.X, 1);
        var limited = Math.Clamp(offset, 0, GetChildCount() - 1);
        Offset = limited + (offset - limited) * 0.25f;
        GetViewport().SetInputAsHandled();
    }

    private void Settle()
    {
        var resting = (Time.GetTicksUsec() - _lastMove) / 1e6f > 0.1f;
        var speed = resting ? 0 : _speed;
        var distance = Offset - Page;
        var turn = Math.Abs(speed) > FlickSpeed ? -Math.Sign(speed)
            : Math.Abs(distance) > PageShareToTurn ? Math.Sign(distance)
            : 0;
        GoTo(Page + turn);
    }

    /// <summary>
    /// Releases the pressed control far outside of it, so the swipe does not end as a click.
    /// The movement comes first, because a button only then notices that the finger has left it.
    /// </summary>
    private void CancelPress()
    {
        _cancellingPress = true;
        var outside = new Vector2(-10000, -10000);
        GetViewport().PushInput(new InputEventMouseMotion
        {
            ButtonMask = MouseButtonMask.Left,
            Position = outside,
            GlobalPosition = outside,
        }, inLocalCoords: true);
        GetViewport().PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left,
            Pressed = false,
            Position = outside,
            GlobalPosition = outside,
        }, inLocalCoords: true);
        _cancellingPress = false;
    }

    /// <summary>Whether the control under the finger moves sideways itself: a slider or a row that is wider than its place.</summary>
    private static bool IsOnSideways(Node node, Vector2 point)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Control { Visible: false }) continue;
            var movesSideways = child switch
            {
                Slider => true,
                ScrollContainer { HorizontalScrollMode: not ScrollContainer.ScrollMode.Disabled } row => row.GetHScrollBar().MaxValue > row.GetHScrollBar().Page,
                _ => false,
            };
            if (movesSideways && ((Control)child).GetGlobalRect().HasPoint(point)) return true;
            if (IsOnSideways(child, point)) return true;
        }
        return false;
    }

    private void Arrange()
    {
        for (var i = 0; i < GetChildCount(); i++)
        {
            if (GetChild(i) is not Control page) continue;
            page.Size = Size;
            page.Position = new Vector2((i - Offset) * Size.X, 0);
            page.Visible = Math.Abs(i - Offset) < 0.999f;
        }
    }
}

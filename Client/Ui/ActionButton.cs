using Godot;

namespace Runepawn.Client.Ui;

/// <summary>
/// A button that can be blocked, e.g. when the player cannot pay. It then looks switched off, but a touch still gets an answer:
/// the button shakes and <see cref="Refused"/> lets the screen show the reason.
/// </summary>
internal partial class ActionButton : Button
{
    private bool _isBlocked;

    public ActionButton() => Pressed += () =>
    {
        if (!IsBlocked)
        {
            Activated?.Invoke();
            return;
        }
        Refusal.Shake(this);
        Refused?.Invoke();
    };

    /// <summary>Pressed while it is not blocked.</summary>
    public event Action? Activated;
    /// <summary>Pressed while it is blocked.</summary>
    public event Action? Refused;

    public bool IsBlocked
    {
        get => _isBlocked;
        set
        {
            _isBlocked = value;
            if (IsNodeReady()) ShowState();
        }
    }

    public override void _Ready() => ShowState();

    private void ShowState()
    {
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            RemoveThemeStyleboxOverride(state);
            if (_isBlocked) AddThemeStyleboxOverride(state, GetThemeStylebox("disabled"));
        }
    }
}

/// <summary>The common answer to a touch that cannot be fulfilled.</summary>
internal static class Refusal
{
    private const float Distance = 6, StepSeconds = 0.06f, FadeSeconds = 0.6f;
    private const string Running = "refusal";
    private static readonly Color Tint = new(1, 0.7f, 0.68f);

    /// <summary>Moves the control a little left and right. It ends where it was.</summary>
    public static void Shake(Control control)
    {
        // A second touch must not take the shifted place for the right one.
        if (control.HasMeta(Running)) return;
        control.SetMeta(Running, true);
        var place = control.Position;
        var tween = control.CreateTween();
        foreach (var part in new[] { -1f, 1f, 0f })
            tween.TweenProperty(control, "position", place + new Vector2(Distance * part, 0), StepSeconds).SetTrans(Tween.TransitionType.Sine);
        tween.TweenCallback(Callable.From(() => control.RemoveMeta(Running)));
    }

    /// <summary>Points at the reason: a red tint that fades away. Nothing moves or grows.</summary>
    public static void Point(Control reason)
    {
        reason.Modulate = Tint;
        reason.CreateTween().TweenProperty(reason, "modulate", Colors.White, FadeSeconds);
    }
}

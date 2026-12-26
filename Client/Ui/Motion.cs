using Godot;

namespace Runepawn.Client.Ui;

/// <summary>
/// Plays the short animations of the interface, one at a time. Add one to every part that moves. Whatever happens in the meantime, an animation
/// ends in its last picture: a new one or <see cref="Finish"/> ends the one before.
/// </summary>
internal sealed partial class Motion : Node
{
    /// <summary>One way: the old screen gets dark, or the new one gets bright.</summary>
    public const float ScreenSeconds = 0.15f;
    /// <summary>A window appears or disappears.</summary>
    public const float WindowSeconds = 0.15f;
    /// <summary>A page slides over the whole screen.</summary>
    public const float PageSeconds = 0.25f;
    /// <summary>A thing jumps into its place.</summary>
    public const float PlaceSeconds = 0.2f;
    /// <summary>A thing gets larger for a moment, so that the player looks at it.</summary>
    public const float PulseSeconds = 0.3f;

    /// <summary>The first frames of a new screen or window may take long, and nothing may be missed then.</summary>
    private const float LongestStep = 0.05f;

    private const float ArrivalOvershoot = 2;

    private Action<float>? _step;
    private Action? _done;
    private float _seconds, _time;

    public bool IsPlaying => _step is not null;

    public override void _Ready() => SetProcess(IsPlaying);

    /// <param name="step">Called with the progress from 0 to 1, at once with 0 and at the end always with 1.</param>
    /// <param name="done">Runs after the last step.</param>
    public void Play(float seconds, Action<float> step, Action? done = null)
    {
        Finish();
        (_seconds, _time, _step, _done) = (seconds, 0, step, done);
        SetProcess(true);
        step(0);
    }

    /// <summary>Shows the last picture at once.</summary>
    public void Finish()
    {
        if (_step is not { } step) return;
        var done = _done;
        (_step, _done) = (null, null);
        SetProcess(false);
        step(1);
        done?.Invoke();
    }

    public override void _Process(double delta)
    {
        _time += Math.Min((float)delta, LongestStep);
        if (_time >= _seconds) Finish();
        else _step?.Invoke(_time / _seconds);
    }

    /// <summary>The part of an animation from one moment to another, as its own progress from 0 to 1.</summary>
    public static float Part(float progress, float from, float to) => Mathf.Clamp((progress - from) / (to - from), 0, 1);

    /// <summary>Fast at first, slow at the end.</summary>
    public static float Slow(float progress) => 1 - Mathf.Pow(1 - progress, 3);

    /// <summary>From 0 to 1, fast at first, a little beyond 1 and back.</summary>
    public static float Settle(float progress, float overshoot) =>
        1 + (overshoot + 1) * Mathf.Pow(progress - 1, 3) + overshoot * Mathf.Pow(progress - 1, 2);

    /// <summary>From 0 up to 1 in the middle and back to 0.</summary>
    public static float Bump(float progress) => Mathf.Sin(Mathf.Clamp(progress, 0, 1) * Mathf.Pi);

    /// <summary>
    /// Draws a control moved and scaled, without a change of its place: containers, touches and measures do not notice it.
    /// </summary>
    /// <param name="pivot">The point of the control that stays in place, its middle when left out.</param>
    public static void Shift(Control control, Vector2 move, float scale = 1, Vector2? pivot = null)
    {
        control.OffsetTransformEnabled = move != Vector2.Zero || scale != 1;
        control.OffsetTransformVisualOnly = true;
        control.OffsetTransformPosition = move;
        control.OffsetTransformScale = Vector2.One * scale;
        control.OffsetTransformPivotRatio = Vector2.Zero;
        control.OffsetTransformPivot = pivot ?? control.Size / 2;
    }

    /// <summary>One moment of a thing that jumps into its place.</summary>
    /// <param name="came">From 0, when nothing can be seen, to 1.</param>
    /// <param name="from">Its scale at the start.</param>
    public static void Arrive(Control control, float came, float from = 0.6f)
    {
        Fade(control, Mathf.Min(came * 3, 1));
        Shift(control, Vector2.Zero, Mathf.Lerp(from, 1, Settle(came, ArrivalOvershoot)));
    }

    /// <summary>Only the light of a control, so it can be used together with another <see cref="CanvasItem.Modulate"/> of its parts.</summary>
    public static void Fade(CanvasItem item, float shown) => item.Modulate = Colors.White with { A = shown };

    /// <summary>The control gets larger and comes back.</summary>
    /// <param name="scale">At its largest.</param>
    public void Pulse(Control control, float scale) => Play(PulseSeconds, t => Shift(control, Vector2.Zero, 1 + (scale - 1) * Bump(t)));
}

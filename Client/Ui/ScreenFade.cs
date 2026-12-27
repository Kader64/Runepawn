using Godot;

namespace Runepawn.Client.Ui;

/// <summary>
/// Covers everything while one screen takes the place of another: the old one gets dark, and the new one gets bright. It starts dark, in the color
/// that the system shows while the game starts.
/// </summary>
internal sealed partial class ScreenFade : CanvasLayer
{
    private readonly ColorRect _cover = new() { Name = "Cover", Color = UiColors.Night };
    private readonly Motion _motion = new();
    private float _dark = 1;

    public ScreenFade() => Layer = 100;

    public override void _Ready()
    {
        AddChild(_cover);
        _cover.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_motion);
        Darken(1);
    }

    /// <param name="swap">Runs when nothing can be seen, at once when it is dark already.</param>
    public void Change(Action swap)
    {
        // What is under a finger belongs to a screen that is leaving.
        _cover.MouseFilter = Control.MouseFilterEnum.Stop;
        var from = _dark;
        _motion.Play(Motion.ScreenSeconds * (1 - from), t => Darken(Mathf.Lerp(from, 1, t)), () =>
        {
            swap();
            _cover.MouseFilter = Control.MouseFilterEnum.Ignore;
            _motion.Play(Motion.ScreenSeconds, t => Darken(1 - t));
        });
        if (from >= 1) _motion.Finish();
    }

    private void Darken(float dark)
    {
        _dark = dark;
        Motion.Fade(_cover, dark);
        Visible = dark > 0;
    }
}

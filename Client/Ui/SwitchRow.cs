using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>A setting that is on or off: its name, a line of explanation and a switch in the look of the sliders. The whole row can be touched.</summary>
internal sealed partial class SwitchRow : TouchButton
{
    private const float MoveSeconds = 0.12f;
    /// <summary>Of the bar of the switch. Its knob goes from one end to the other.</summary>
    private static readonly Vector2 Bar = new(144, 60);

    private readonly ProgressBar _bar = new() { MaxValue = 1, Step = 0, ShowPercentage = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly TextureRect _knob = new() { MouseFilter = MouseFilterEnum.Ignore };
    private Tween? _move;

    [Export] public string NameKey { get; set; } = "";
    [Export] public string NoteKey { get; set; } = "";

    public bool IsOn => ButtonPressed;

    public override void _Ready()
    {
        (ToggleMode, FocusMode, CustomMinimumSize) = (true, FocusModeEnum.None, new Vector2(0, SmallestTouch));
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());

        var texts = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        texts.AddThemeConstantOverride("separation", 0);
        AddChild(texts);
        texts.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var name = new Label { Text = NameKey, MouseFilter = MouseFilterEnum.Ignore };
        name.AddThemeFontSizeOverride("font_size", TextSize.Button);
        texts.AddChild(name);
        texts.AddChild(new Label { Text = NoteKey, ThemeTypeVariation = ThemeVariations.NoteLabel, MouseFilter = MouseFilterEnum.Ignore });

        AddChild(_bar);
        _bar.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight);
        (_bar.OffsetLeft, _bar.OffsetTop, _bar.OffsetRight, _bar.OffsetBottom) = (-Bar.X, -Bar.Y / 2, 0, Bar.Y / 2);
        _knob.Texture = GetThemeIcon("grabber", nameof(HSlider));
        _bar.AddChild(_knob);
        Toggled += isOn =>
        {
            _move?.Kill();
            _move = CreateTween();
            _move.TweenMethod(Callable.From<float>(Lay), (float)_bar.Value, isOn ? 1f : 0f, MoveSeconds);
        };
        Lay(IsOn ? 1 : 0);
    }

    /// <summary>Shows the saved setting. This is not a change made by the player.</summary>
    public void Show(bool isOn)
    {
        SetPressedNoSignal(isOn);
        Lay(isOn ? 1 : 0);
    }

    /// <param name="on">0 is off and 1 is on.</param>
    private void Lay(float on)
    {
        _bar.Value = on;
        // The middle of the knob stays half of the height of the bar from each end.
        _knob.Position = new Vector2(Mathf.Lerp(Bar.Y / 2, Bar.X - Bar.Y / 2, on), Bar.Y / 2) - _knob.Texture.GetSize() / 2;
    }
}

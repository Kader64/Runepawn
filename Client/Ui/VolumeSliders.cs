using Godot;

namespace Runepawn.Client.Ui;

/// <summary>The volume of the music and of the effects. The screen decides when it is applied and saved.</summary>
internal sealed partial class VolumeSliders : VBoxContainer
{
    private const int NameWidth = 280;

    private readonly HSlider _music = Slider("Music");
    private readonly HSlider _effects = Slider("Effects");

    /// <summary>The player moves a slider.</summary>
    public event Action? Changed;
    /// <summary>The player lifted the finger after a move.</summary>
    public event Action? Released;

    public float Music => (float)_music.Value;
    public float Effects => (float)_effects.Value;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // The rows are high enough for a finger, so they need no space between them.
        AddThemeConstantOverride("separation", 0);
        Add("ui.volume.music", _music);
        Add("ui.volume.effects", _effects);
    }

    /// <summary>Shows the saved volume. This is not a change made by the player.</summary>
    public void Show(float music, float effects)
    {
        _music.SetValueNoSignal(music);
        _effects.SetValueNoSignal(effects);
    }

    private void Add(string nameKey, HSlider slider)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Parts);
        var name = new Label { Text = nameKey, CustomMinimumSize = new Vector2(NameWidth, 0), MouseFilter = MouseFilterEnum.Ignore };
        name.AddThemeFontSizeOverride("font_size", TextSize.Button);
        row.AddChild(name);
        row.AddChild(slider);
        AddChild(row);
        slider.ValueChanged += _ => Changed?.Invoke();
        slider.DragEnded += _ => Released?.Invoke();
    }

    /// <summary>The whole row can be touched, not only the thin bar.</summary>
    private static HSlider Slider(string name) => new()
    {
        Name = name, MaxValue = 1, Step = 0.05, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill,
        CustomMinimumSize = new Vector2(0, TouchButton.SmallestTouch),
    };
}

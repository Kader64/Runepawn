using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>What is written over the board while it shows how the match has ended. A touch anywhere goes on to the result.</summary>
internal sealed partial class EndingOverlay() : DesignedOverlay(shortHeight: 1800)
{
    /// <summary>How dark the board gets after a defeat.</summary>
    private const float Darkness = 0.6f;
    private const float DarkenSeconds = 0.9f, CaptionSeconds = 0.35f, CaptionWait = 0.45f, CaptionLeave = 0.2f;

    private readonly Motion _motion = new();
    private readonly ColorRect _shade = new() { Color = UiColors.Night, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _caption = HudStyle.Outlined(HudStyle.Text(TextSize.Place, HorizontalAlignment.Center), 44);

    public event Action? Skipped;

    /// <summary>Translation key, empty after a defeat.</summary>
    public string Caption => _caption.Text;

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        _caption.AutoTranslateMode = AutoTranslateModeEnum.Always;
        AddChild(_motion);
        AddChild(_shade);
        _shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(Content);
        Content.AddChild(_caption);
        Resized += Arrange;
        Arrange();
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Skipped?.Invoke();
    }

    /// <summary>The last round is over.</summary>
    public void ShowTimeUp() => Show("matchview.ending.time_up", UiColors.Cream, darkness: 0, wait: 0, MatchTuning.TimeUpSeconds);

    public void ShowEnding(MatchEnding ending)
    {
        var lost = ending.Look == ResultLook.Defeat;
        Show(ending.Look switch
        {
            ResultLook.Victory => "matchview.ending.won",
            ResultLook.Place => $"matchview.place.{ending.Place}",
            // The board says it: somebody else's pawns, and the light goes out.
            _ => "",
        }, UiColors.Amber, lost ? Darkness : 0, CaptionWait, lost ? MatchTuning.DefeatSeconds : MatchTuning.VictorySeconds);
        UiSound.Play(this, lost ? SoundNames.Defeat : SoundNames.Victory);
    }

    private void Show(string caption, Color color, float darkness, float wait, double seconds)
    {
        Visible = true;
        _caption.Text = caption;
        _caption.AddThemeColorOverride("font_color", color);
        var length = (float)seconds;
        _motion.Play(length, t =>
        {
            var time = t * length;
            Motion.Fade(_shade, darkness * Motion.Part(time, 0, DarkenSeconds));
            Motion.Arrive(_caption, Motion.Part(time, wait, wait + CaptionSeconds));
            // Gone before the title of the result comes to the same place.
            if (time > length - CaptionLeave) Motion.Fade(_caption, (length - time) / CaptionLeave);
        });
    }

    private void Arrange()
    {
        FitContent();
        // Exactly where the title of the result comes next.
        Place(_caption, At(212, 32), 1040, 220);
    }
}

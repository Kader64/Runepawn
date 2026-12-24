using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>Takes the place of the Play button while the player must wait after leaving a match.</summary>
internal sealed partial class SearchBlock : PanelContainer
{
    private readonly Label _time = new()
    {
        ThemeTypeVariation = ThemeVariations.SubheadingLabel,
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private ulong _endsAt;

    /// <summary>The player may search again.</summary>
    public event Action? Ended;

    public bool IsActive => LeftMs > 0;
    public string Time => _time.Text;

    private ulong LeftMs => _endsAt > Godot.Time.GetTicksMsec() ? _endsAt - Godot.Time.GetTicksMsec() : 0;

    public override void _Ready()
    {
        ThemeTypeVariation = ThemeVariations.InfoPanel;
        AddChild(_time);
        _time.AddThemeFontSizeOverride("font_size", TextSize.Window);
        // Digits of one width, so the time does not move while it runs.
        _time.AddThemeFontOverride("font", _time.GetThemeFont("font", ThemeVariations.BalanceLabel));
        _time.AddThemeColorOverride("font_color", UiColors.Amber);
        SetProcess(false);
    }

    /// <param name="leftMs">0 ends the block.</param>
    public void Start(int leftMs)
    {
        _endsAt = Godot.Time.GetTicksMsec() + (ulong)Math.Max(leftMs, 0);
        SetProcess(IsActive);
        ShowTime();
    }

    public override void _Process(double delta)
    {
        ShowTime();
        if (IsActive) return;
        SetProcess(false);
        Ended?.Invoke();
    }

    private void ShowTime()
    {
        // Rounded up, so that it never shows zero while the player still has to wait.
        var left = TimeSpan.FromSeconds(Math.Ceiling(LeftMs / 1000d));
        _time.Text = left.TotalHours >= 1 ? $"{(int)left.TotalHours}:{left:mm\\:ss}" : $"{left.Minutes}:{left.Seconds:00}";
    }
}

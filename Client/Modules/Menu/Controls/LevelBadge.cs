using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Menu;

/// <summary>The new level of the player and what it gave, for a moment over the pawns. Lets touches through.</summary>
internal sealed partial class LevelBadge : Control
{
    /// <summary>The whole time, with the appearing and the end.</summary>
    public const float Seconds = 1.5f;
    /// <summary>Parts of this time.</summary>
    private const float Appears = 0.2f, Leaves = 0.85f;
    private const float SmallScale = 0.5f, Overshoot = 1.7f;
    private const float RaysSize = 1100, Width = 504, SymbolSize = 64;

    private readonly Motion _motion = new();
    private readonly Rays _rays = new();
    private readonly PanelContainer _plate = new() { Name = "Plate", ThemeTypeVariation = ThemeVariations.BlockPanel, MouseFilter = MouseFilterEnum.Ignore };
    private readonly VBoxContainer _rows = new() { MouseFilter = MouseFilterEnum.Ignore };

    public bool IsPlaying => _motion.IsPlaying;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Visible = false;
        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, Spacing.Parts);
        _rows.AddThemeConstantOverride("separation", Spacing.Small);
        margin.AddChild(_rows);
        _plate.AddChild(margin);
        foreach (var part in new Node[] { _rays, _plate, _motion }) AddChild(part);
    }

    /// <param name="over">The badge stands in the middle of it.</param>
    /// <param name="reward">What the level gave.</param>
    public void Play(Control over, int level, Wallet reward, ILocalizer texts)
    {
        Look.Clear(_rows);
        _rows.AddChild(Look.Line("menu.level.title", ThemeVariations.SubheadingLabel, default, TextSize.Subheading));
        var number = Look.Plain(texts.Translate("menu.level.number", level), ThemeVariations.TitleLabel, default, TextSize.Title, HorizontalAlignment.Center);
        number.AddThemeColorOverride("font_color", UiColors.Amber);
        _rows.AddChild(number);
        if (reward is not { Crowns: 0, Runes: 0 }) _rows.AddChild(RewardRow(reward));

        UiSound.Play(this, SoundNames.LevelUp);
        Visible = true;
        _motion.Play(Seconds, t =>
        {
            var size = _plate.Size = new Vector2(Width, 0).Max(_plate.GetCombinedMinimumSize());
            var middle = GetGlobalTransform().AffineInverse() * over.GetGlobalRect().GetCenter();
            _plate.Position = middle - size / 2;
            _rays.Place(middle, RaysSize);
            var (came, left) = (Motion.Part(t, 0, Appears), Motion.Slow(Motion.Part(t, Leaves, 1)));
            Motion.Fade(this, Mathf.Min(came * 2, 1) * (1 - left));
            Motion.Shift(_plate, Vector2.Zero, Mathf.Lerp(SmallScale, 1, Motion.Settle(came, Overshoot)));
        }, () => Visible = false);
    }

    public void Finish() => _motion.Finish();

    private static HBoxContainer RewardRow(Wallet reward)
    {
        var row = new HBoxContainer { Name = "Reward", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Label);
        foreach (var (currency, amount) in new[] { (Currency.Crowns, reward.Crowns), (Currency.Runes, reward.Runes) })
        {
            if (amount <= 0) continue;
            row.AddChild(Look.Symbol(Look.Icon(currency), Vector2.One * SymbolSize));
            row.AddChild(Look.Plain("+" + Look.Number(amount), ThemeVariations.SubheadingLabel, default, TextSize.Strong));
        }
        return row;
    }
}

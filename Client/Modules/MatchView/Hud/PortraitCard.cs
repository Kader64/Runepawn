using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

internal enum CardLook
{
    Idle,
    /// <summary>Can do something now.</summary>
    Ready,
    /// <summary>Not on the track, or its ability is spent.</summary>
    Off,
}

/// <summary>A button with a portrait. Below it are the uses of the ability, or a word.</summary>
internal sealed partial class PortraitCard : Button
{
    private const int FooterHeight = 82;
    private static readonly string[] States = ["normal", "hover", "pressed", "hover_pressed"];

    private readonly bool _isCommander;
    private readonly Portrait _picture;
    private readonly UseMarks _uses = new(44);
    private readonly Label _text = HudStyle.Text(42, HorizontalAlignment.Center);

    public PortraitCard(Texture2D picture, bool isCommander = false)
    {
        _isCommander = isCommander;
        _picture = new Portrait(1.5f) { Texture = picture };
        ThemeTypeVariation = ThemeVariations.MatchCard;
        CustomMinimumSize = new Vector2(196, 290);
        FocusMode = FocusModeEnum.None;
    }

    public bool IsLit { get; private set; }

    public override void _Ready()
    {
        AddChild(_picture);
        _picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_picture.OffsetLeft, _picture.OffsetTop, _picture.OffsetRight, _picture.OffsetBottom) = (12, 12, -12, -FooterHeight);

        foreach (var footer in new Control[] { _uses, _text })
        {
            AddChild(footer);
            footer.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            (footer.OffsetTop, footer.OffsetBottom) = (-FooterHeight - 16, -28);
        }
        HudStyle.Outlined(_text, 14);
    }

    public void Show(CardLook look)
    {
        IsLit = look == CardLook.Ready;
        ThemeTypeVariation = !IsLit ? ThemeVariations.MatchCard
            : _isCommander ? ThemeVariations.CommanderCardReady : ThemeVariations.MatchCardReady;
        // The grey look belongs to disabled buttons, but this card can still be opened and read.
        foreach (var state in States)
        {
            if (look == CardLook.Off) AddThemeStyleboxOverride(state, GetThemeStylebox("disabled", ThemeVariations.MatchCard));
            else RemoveThemeStyleboxOverride(state);
        }
        _picture.Modulate = look == CardLook.Off ? new Color(0.5f, 0.48f, 0.56f) : Colors.White;
    }

    public void ShowUses(int? left, int? limit, bool hasCooldown, int cooldownLeft)
    {
        _uses.Show(left, limit, hasCooldown, cooldownLeft);
        (_uses.Visible, _text.Visible) = (true, false);
    }

    public void ShowText(string text)
    {
        _text.Text = text;
        (_uses.Visible, _text.Visible) = (false, true);
    }
}

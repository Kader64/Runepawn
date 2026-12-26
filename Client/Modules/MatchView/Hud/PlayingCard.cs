using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.MatchView.Hud;

internal enum CardLight
{
    /// <summary>The pawn can do nothing now, so its card is dark.</summary>
    Off,
    /// <summary>Green: the pawn can move or be cured.</summary>
    Move,
    /// <summary>Light blue: the pawn can leave the start base.</summary>
    Leave,
    /// <summary>Gold: the ability can be used, or the commander's order carried out.</summary>
    Use,
}

/// <summary>The card of a pawn that plays, with the uses of its ability in the place of the name.</summary>
internal sealed partial class PlayingCard : CardButton
{
    public const int Width = 252, Height = 338;
    /// <summary>How far the light reaches outside the card.</summary>
    private const int LightEdge = 30;
    /// <summary>The middle of the lower field of the card, in parts of its height.</summary>
    public const float FooterMiddle = 0.852f;
    /// <summary>The ability is ready again: how long the card shines, how bright, and how far its light goes away from it.</summary>
    private const float ReadySeconds = 0.4f, ReadyShine = 0.9f, ReadyReach = 1.15f;

    private readonly TextureRect _light = Look.Picture(null, new Rect2(-LightEdge, -LightEdge, Width + 2 * LightEdge, Height + 2 * LightEdge));
    private readonly Control _place = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly UseMarks _uses = new(TextSize.Text);
    private readonly TextureRect _flash = Look.Picture(Look.Ui(UiNames.CardLightUse), new Rect2(-LightEdge, -LightEdge, Width + 2 * LightEdge, Height + 2 * LightEdge));
    private readonly Motion _motion = new();
    private CharacterCard? _card;
    private bool? _wasReady;
    private (PawnTypeId, PawnSetId?)? _shown;

    public PlayingCard()
    {
        CustomMinimumSize = new Vector2(Width, Height);
        FocusMode = FocusModeEnum.None;
        MouseFilter = MouseFilterEnum.Stop;
        foreach (var part in new Control[] { _place, _light, _uses, _flash }) AddChild(part);
        _flash.Visible = false;
        AddChild(_motion);
        _uses.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        _uses.GrowVertical = GrowDirection.Both;
        _uses.OffsetTop = _uses.OffsetBottom = Height * FooterMiddle;
    }

    public CardLight Light { get; private set; }
    public bool IsLit => Light != CardLight.Off;

    public void Show(PawnState pawn, PawnSetId? set, AbilityKind? kind, CardLight light)
    {
        if (_shown != (pawn.Type, set))
        {
            _shown = (pawn.Type, set);
            _motion.Finish();
            Look.Clear(_place);
            _place.AddChild(_card = CharacterCard.ForPlay(pawn.Type, set, Width));
        }
        Light = light;
        _light.Visible = IsLit;
        if (IsLit) _light.Texture = Look.Ui(light switch
        {
            CardLight.Move => UiNames.CardLightMove,
            CardLight.Leave => UiNames.CardLightLeave,
            _ => UiNames.CardLightUse,
        });
        _card!.SetDark(!IsLit);
        _uses.Modulate = IsLit ? Colors.White : UiColors.Dimmed;
        var isReady = pawn is { AbilityCooldownLeft: 0, AbilityUsesLeft: not 0 };
        // In the start base it cannot be used yet, so there is nothing to look at.
        if (isReady && _wasReady == false && pawn.Location.Zone == PawnZone.Track) Flash();
        _wasReady = isReady;
        _uses.Show(pawn.AbilityUsesLeft, pawn.AbilityUses, pawn.AbilityCooldownTurns is not null, pawn.AbilityCooldownLeft, kind == AbilityKind.Home);
    }

    /// <summary>One golden flash.</summary>
    private void Flash()
    {
        _flash.Visible = true;
        _motion.Play(ReadySeconds, t =>
        {
            var light = 1 + ReadyShine * (1 - t);
            // More red and green than blue, so that it is gold.
            _place.Modulate = new Color(light, Mathf.Lerp(1, light, 0.8f), 1);
            Motion.Fade(_flash, 1 - t * t);
            Motion.Shift(_flash, Vector2.Zero, Mathf.Lerp(1, ReadyReach, Motion.Slow(t)));
        }, () => _flash.Visible = false);
    }
}

using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The viewer's commander on their banner. It shines when its ability can be used, and the uses are on a small plate.</summary>
internal sealed partial class CommanderButton : CardButton
{
    private const int BadgeHeight = 80, BadgeOverhang = 8;

    private readonly RoundPortrait _portrait;
    private readonly PanelContainer _badge = new() { CustomMinimumSize = new Vector2(0, BadgeHeight), MouseFilter = MouseFilterEnum.Ignore };
    private readonly UseMarks _uses = new(TextSize.Note);

    public CommanderButton(RoundPortrait portrait)
    {
        _portrait = portrait;
        FocusMode = FocusModeEnum.None;
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <summary>Its ability can be used now.</summary>
    public bool IsLit { get; private set; }

    public override void _Ready()
    {
        AddChild(_badge);
        _badge.AddChild(_uses);
        _badge.SetAnchorsPreset(LayoutPreset.CenterBottom);
        _badge.GrowHorizontal = GrowDirection.Both;
        (_badge.OffsetLeft, _badge.OffsetRight) = (0, 0);
        (_badge.OffsetTop, _badge.OffsetBottom) = (BadgeOverhang - BadgeHeight, BadgeOverhang);
    }

    public void Show(CommanderState state, bool isUsable)
    {
        IsLit = isUsable;
        Disabled = !IsLit;
        _portrait.Show(state.Commander, IsLit ? UiNames.PortraitReady : state.Rim, isDark: !IsLit, hasLight: IsLit);
        _badge.ThemeTypeVariation = IsLit ? ThemeVariations.BadgeReadyPanel : ThemeVariations.BadgePanel;
        _uses.Show(state.UsesLeft, state.Uses, state.HasCooldown, state.CooldownLeft);
        _badge.ResetSize();
    }
}

/// <param name="Rim">One of <see cref="UiNames"/>, while its ability cannot be used.</param>
/// <param name="Uses">Uses per match, <c>null</c> when unlimited or not known yet.</param>
internal readonly record struct CommanderState(CommanderId Commander, string Rim, int? UsesLeft, int? Uses, bool HasCooldown, int CooldownLeft);

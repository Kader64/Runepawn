using Godot;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One opponent over the board. The time left is shown during their turn, and otherwise the panel is darker.</summary>
internal abstract partial class OpponentPanel : Control
{
    /// <summary>As high as the menu button next to it.</summary>
    public const int Height = HudStyle.MenuButtonSize;

    private static readonly Color Waiting = new(0.66f, 0.64f, 0.74f);

    protected OpponentPanel(SeatInfo player)
    {
        Player = player;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new Vector2(0, Height);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public SeatInfo Player { get; }
    public abstract WaitingEffects WaitingEffects { get; }
    public bool IsActive { get; private set; }

    public override void _Ready()
    {
        var panel = new PanelContainer { ThemeTypeVariation = Player.Style.Panel, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Fill(panel);
        SetActive(false);
        ShowHomes(0);
    }

    /// <summary>Called once, when the panel is ready.</summary>
    protected abstract void Fill(PanelContainer panel);

    public abstract void ShowHomes(int count);

    /// <param name="isStandIn">A bot plays for a player who is away or left. A bot from the start needs no such note.</param>
    public abstract void ShowBot(bool isStandIn);

    public abstract void ShowTime(long leftMs);

    /// <summary>Shows the time and makes room for it, or takes it away.</summary>
    protected abstract void ShowTimer(bool visible);

    public void SetActive(bool active)
    {
        IsActive = active;
        ShowTimer(active);
        Modulate = active ? Colors.White : Waiting;
    }
}

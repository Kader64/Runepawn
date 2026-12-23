using Godot;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One opponent over the board. During their turn the time left is below the panel, and otherwise the panel is darker.</summary>
internal abstract partial class OpponentPanel : Control
{
    /// <summary>As high as the menu button next to it.</summary>
    protected const int PanelHeight = HudStyle.MenuButtonSize;
    /// <summary>Height of the digits and the bar. The font adds empty space above and below, which may overlap the panel.</summary>
    private const int TimeHeight = 30;
    private const int TimeGap = 8;
    /// <summary>With the place for the time, so nothing moves when the turn changes.</summary>
    public const int Height = PanelHeight + TimeGap + TimeHeight;

    /// <summary>The time looks like the viewer's own, only smaller. The bar of the theme cannot be drawn this low without a scale.</summary>
    private const float TimeScale = 0.5f;
    private static readonly Color Waiting = new(0.66f, 0.64f, 0.74f);

    private readonly TurnTimer _timer = new(76) { Scale = Vector2.One * TimeScale, Visible = false };

    protected OpponentPanel(SeatInfo player)
    {
        Player = player;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new Vector2(0, Height);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public SeatInfo Player { get; }
    public bool IsActive => _timer.Visible;

    /// <summary>Everything that gets darker.</summary>
    protected Control Face { get; } = new() { MouseFilter = MouseFilterEnum.Ignore };

    public override void _Ready()
    {
        var panel = new PanelContainer { ThemeTypeVariation = Player.Style.Panel, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(Face);
        Face.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Fill(panel);
        AddChild(_timer);

        Resized += Arrange;
        Arrange();
        SetActive(false);
        ShowHomes(0);
    }

    /// <summary>Called once, when the panel is ready.</summary>
    protected abstract void Fill(PanelContainer panel);

    public abstract void ShowHomes(int count);

    /// <param name="isStandIn">A bot plays for a player who is away or left. A bot from the start needs no such note.</param>
    public abstract void ShowBot(bool isStandIn);

    public void ShowTime(long leftMs) => _timer.ShowTime(leftMs);

    public void SetActive(bool active)
    {
        _timer.Visible = active;
        Face.Modulate = active ? Colors.White : Waiting;
    }

    private void Arrange()
    {
        Face.Size = new Vector2(Size.X, PanelHeight);
        _timer.Size = new Vector2(Size.X / TimeScale, 0);
        _timer.Position = new Vector2(0, PanelHeight + TimeGap + (TimeHeight - _timer.GetCombinedMinimumSize().Y * TimeScale) / 2);
    }
}

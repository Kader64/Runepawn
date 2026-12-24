using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One of several opponents, in their own color: name, pawns in home and the time as a small bar.</summary>
internal sealed partial class OpponentTile(SeatInfo player) : OpponentPanel(player)
{
    /// <summary>The bar of the theme is made for wide panels. Here it is drawn at half size, with its whole frame.</summary>
    private const float TimeScale = 0.5f;
    private const float TimeHeight = 60;
    /// <summary>Keeps the bar away from the cut corners.</summary>
    private const float TimeInset = 40;

    private readonly HBoxContainer _title = HudStyle.Spaced(new HBoxContainer(), Spacing.Small);
    private readonly HBoxContainer _homes = HudStyle.Spaced(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, Spacing.Small);
    private readonly TextureRect[] _pawns =
        [.. Enumerable.Range(0, Board.PawnsPerPlayer).Select(_ => Look.Symbol(null, new Vector2(34, 40)))];
    private readonly TextureRect _bot = Look.Symbol(Look.Ui(UiNames.IconBot), new Vector2(40, 40));
    private readonly ProgressBar _time = new()
    {
        ShowPercentage = false,
        MaxValue = MatchTuning.FullTurnMs,
        Step = 0,
        MouseFilter = MouseFilterEnum.Ignore,
        Scale = Vector2.One * TimeScale,
    };

    public override WaitingEffects WaitingEffects { get; } = new(40);

    protected override void Fill(PanelContainer panel)
    {
        var name = HudStyle.Outlined(HudStyle.Text(TextSize.Note, HorizontalAlignment.Center), 12);
        name.Text = Player.Name;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.AddChild(name);
        _title.AddChild(_bot);
        _bot.Visible = false;
        foreach (var pawn in _pawns) _homes.AddChild(pawn);
        _homes.AddChild(WaitingEffects);
        foreach (var part in new Control[] { _title, _homes, _time }) AddChild(part);
        Resized += PlaceTime;
        PlaceTime();
    }

    public override void ShowHomes(int count)
    {
        for (var i = 0; i < _pawns.Length; i++)
            _pawns[i].Texture = Look.Ui(i < count ? Player.Style.HomeIcon : UiNames.IconPawnNotHome);
    }

    public override void ShowBot(bool isStandIn) => _bot.Visible = isStandIn;

    public override void ShowTime(long leftMs) => _time.Value = Math.Max(0, leftMs);

    protected override void ShowTimer(bool visible)
    {
        _time.Visible = visible;
        // Without the time the rest moves to the middle.
        Place(_title, visible ? 9 : 22, 48);
        Place(_homes, visible ? 61 : 82, 40);
    }

    private void PlaceTime()
    {
        _time.Position = new Vector2(TimeInset, 108);
        _time.Size = new Vector2((Size.X - 2 * TimeInset) / TimeScale, TimeHeight);
    }

    private static void Place(Control part, float top, float height)
    {
        part.SetAnchorsPreset(LayoutPreset.TopWide);
        (part.OffsetLeft, part.OffsetRight, part.OffsetTop, part.OffsetBottom) = (18, -18, top, top + height);
    }
}

using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One of several opponents, in their own color: name, pawns in home and, during their turn, the time left. The others are darker.</summary>
internal sealed partial class OpponentTile : Control
{
    private static readonly string[] Panels = [ThemeVariations.EnemyPanel, ThemeVariations.GreenPanel, ThemeVariations.YellowPanel];

    private static readonly Color Waiting = new(0.72f, 0.72f, 0.76f);

    private readonly string _name;
    private readonly string _panel;
    private readonly HBoxContainer _title = HudStyle.Spaced(new HBoxContainer(), 6);
    private readonly HBoxContainer _homes = HudStyle.Spaced(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 6);
    private readonly TextureRect[] _pawns =
        [.. Enumerable.Range(0, Board.PawnsPerPlayer).Select(_ => HudStyle.Picture(null, new Vector2(42, 50)))];
    private readonly TextureRect _bot = HudStyle.Picture(HudStyle.Ui(UiNames.IconBot), new Vector2(40, 40));
    private readonly ProgressBar _time = new()
    {
        ShowPercentage = false,
        MaxValue = MatchTuning.FullTurnMs,
        Step = 0,
        MouseFilter = MouseFilterEnum.Ignore,
        Visible = false,
    };

    /// <param name="turnsAfterViewer">1 for the opponent who plays right after the viewer.</param>
    public OpponentTile(string name, int turnsAfterViewer)
    {
        (_name, _panel) = (name, Panels[turnsAfterViewer - 1]);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new Vector2(0, OpponentRow.Height);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public bool IsActive => _time.Visible;

    public override void _Ready()
    {
        var panel = new PanelContainer { ThemeTypeVariation = _panel, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var name = HudStyle.Outlined(HudStyle.Text(42, HorizontalAlignment.Center), 12);
        name.Text = _name;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.AddChild(name);
        _bot.Visible = false;
        _title.AddChild(_bot);
        foreach (var pawn in _pawns) _homes.AddChild(pawn);
        foreach (var part in new Control[] { _title, _homes, _time }) AddChild(part);
        SetActive(false);
        ShowHomes(0);
    }

    public void ShowHomes(int count)
    {
        for (var i = 0; i < _pawns.Length; i++)
            _pawns[i].Texture = HudStyle.Ui(i < count ? UiNames.IconPawnHome : UiNames.IconPawnNotHome);
    }

    public void ShowBot(bool isBot) => _bot.Visible = isBot;

    public void ShowTime(long leftMs) => _time.Value = Math.Max(0, leftMs);

    public void SetActive(bool active)
    {
        _time.Visible = active;
        Modulate = active ? Colors.White : Waiting;
        // Without the time the rest moves to the middle.
        Place(_title, active ? 4 : 22, 52);
        Place(_homes, active ? 50 : 80, 50);
        Place(_time, 97, 57);
    }

    private static void Place(Control part, float top, float height)
    {
        part.SetAnchorsPreset(LayoutPreset.TopWide);
        (part.OffsetLeft, part.OffsetRight, part.OffsetTop, part.OffsetBottom) = (18, -18, top, top + height);
    }
}

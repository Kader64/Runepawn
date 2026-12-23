using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One of several opponents, in their own color: name and pawns in home.</summary>
internal sealed partial class OpponentTile(SeatInfo player) : OpponentPanel(player)
{
    private readonly TextureRect[] _pawns =
        [.. Enumerable.Range(0, Board.PawnsPerPlayer).Select(_ => HudStyle.Picture(null, new Vector2(38, 46)))];
    private readonly TextureRect _bot = HudStyle.Picture(HudStyle.Ui(UiNames.IconBot), new Vector2(40, 40));

    protected override void Fill(PanelContainer panel)
    {
        var name = HudStyle.Outlined(HudStyle.Text(42, HorizontalAlignment.Center), 12);
        name.Text = Player.Name;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var title = HudStyle.Spaced(new HBoxContainer(), 6);
        title.AddChild(name);
        title.AddChild(_bot);
        _bot.Visible = false;
        var homes = HudStyle.Spaced(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 6);
        foreach (var pawn in _pawns) homes.AddChild(pawn);
        var content = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 4);
        content.AddChild(title);
        content.AddChild(homes);
        panel.AddChild(content);
    }

    public override void ShowHomes(int count)
    {
        for (var i = 0; i < _pawns.Length; i++)
            _pawns[i].Texture = HudStyle.Ui(i < count ? Player.Style.HomeIcon : UiNames.IconPawnNotHome);
    }

    public override void ShowBot(bool isStandIn) => _bot.Visible = isStandIn;
}

using Godot;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The only opponent, across the whole width: avatar, name and pawns in home.</summary>
internal sealed partial class EnemyBanner(SeatInfo player, ILocalizer localizer) : OpponentPanel(player)
{
    private readonly Label _name = HudStyle.Outlined(HudStyle.Text(62), 14);
    private readonly HomeRow _homes = new() { Alignment = BoxContainer.AlignmentMode.End };

    protected override void Fill(PanelContainer panel)
    {
        var row = HudStyle.Spaced(new HBoxContainer(), 24);
        panel.AddChild(row);
        row.AddChild(Space(PanelHeight - 16));
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(_name);
        row.AddChild(_homes);
        row.AddChild(Space(4));

        // From edge to edge, over the frame of the banner.
        var avatar = new Avatar { Size = new Vector2(PanelHeight, PanelHeight) };
        Face.AddChild(avatar);
        avatar.ShowPlayer(Player);
        ShowBot(false);
    }

    public override void ShowHomes(int count) => _homes.Show(count);

    public override void ShowBot(bool isStandIn) =>
        _name.Text = isStandIn ? localizer.Translate("matchview.enemy.bot", Player.Name) : Player.Name;

    private static Control Space(float width) => new() { CustomMinimumSize = new Vector2(width, 0), MouseFilter = MouseFilterEnum.Ignore };
}

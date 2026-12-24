using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The only opponent, across the whole width: avatar, name, pawns in home and the time below the name.</summary>
internal sealed partial class EnemyBanner(SeatInfo player, ILocalizer localizer) : OpponentPanel(player)
{
    private readonly Label _name = HudStyle.Outlined(HudStyle.Text(TextSize.Strong), 14);
    /// <summary>The viewer's own timer at half size, because the bar of the theme cannot be drawn this low without a scale.</summary>
    private const float TimeScale = 0.5f;
    private readonly TurnTimer _timer = new(TextSize.Heading) { Scale = Vector2.One * TimeScale };
    /// <summary>Keeps the scale, which a container would reset.</summary>
    private readonly Control _time = new() { CustomMinimumSize = new Vector2(0, 40), MouseFilter = MouseFilterEnum.Ignore };
    private readonly HomeRow _homes = new() { Alignment = BoxContainer.AlignmentMode.End };

    public override WaitingEffects WaitingEffects { get; } = new(60);

    protected override void Fill(PanelContainer panel)
    {
        var row = HudStyle.Spaced(new HBoxContainer(), Spacing.Parts);
        panel.AddChild(row);
        row.AddChild(Space(Height - 16));
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var middle = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, -4);
        middle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        middle.AddChild(_name);
        middle.AddChild(_time);
        _time.AddChild(_timer);
        _time.Resized += PlaceTime;
        row.AddChild(middle);
        row.AddChild(WaitingEffects);
        row.AddChild(_homes);
        row.AddChild(Space(4));

        // From edge to edge, over the frame of the banner.
        var avatar = new Avatar { Size = new Vector2(Height, Height) };
        AddChild(avatar);
        avatar.Show(Player.Name, Player.IsBot, Player.Style.Avatar);
        ShowBot(false);
    }

    public override void ShowHomes(int count) => _homes.Show(count);

    public override void ShowBot(bool isStandIn) =>
        _name.Text = isStandIn ? localizer.Translate("matchview.enemy.bot", Player.Name) : Player.Name;

    public override void ShowTime(long leftMs) => _timer.ShowTime(leftMs);

    protected override void ShowTimer(bool visible)
    {
        _time.Visible = visible;
        HudStyle.Sized(_name, visible ? TextSize.Button : TextSize.Strong);
    }

    private void PlaceTime()
    {
        _timer.Size = new Vector2(_time.Size.X / TimeScale, 0);
        // The font adds empty space above and below the digits, which may overlap the name.
        _timer.Position = new Vector2(0, (_time.Size.Y - _timer.GetCombinedMinimumSize().Y * TimeScale) / 2);
    }

    private static Control Space(float width) => new() { CustomMinimumSize = new Vector2(width, 0), MouseFilter = MouseFilterEnum.Ignore };
}

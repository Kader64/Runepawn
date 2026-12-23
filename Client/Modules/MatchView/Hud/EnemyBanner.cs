using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The opponent: name, pawns in home and, only during their turn, the time left.</summary>
internal sealed partial class EnemyBanner : Control
{
    public const int Height = 160;

    private readonly ILocalizer _localizer;
    private readonly Label _letter = HudStyle.Outlined(HudStyle.Text(96, HorizontalAlignment.Center), 18);
    private readonly Label _name = HudStyle.Outlined(HudStyle.Text(62), 14);
    private readonly TurnTimer _timer = new(42) { Visible = false };
    private readonly HomeRow _homes = new() { Alignment = BoxContainer.AlignmentMode.End };
    private bool _isBot;

    public EnemyBanner(ILocalizer localizer) => _localizer = localizer;

    public string PlayerName { get; private set; } = "";
    public bool IsActive => _timer.Visible;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(HudStyle.OpponentWidth, Height);
        var panel = new PanelContainer { ThemeTypeVariation = ThemeVariations.EnemyPanel };
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var row = HudStyle.Spaced(new HBoxContainer(), 24);
        panel.AddChild(row);

        row.AddChild(Space(Height - 16));
        var middle = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 0);
        middle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        middle.AddChild(_name);
        middle.AddChild(_timer);
        row.AddChild(middle);
        row.AddChild(_homes);
        row.AddChild(Space(4));

        // From edge to edge, over the frame of the banner.
        var avatar = new PanelContainer
        {
            ThemeTypeVariation = ThemeVariations.EnemyAvatarPanel,
            Size = new Vector2(Height, Height),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        avatar.AddChild(_letter);
        AddChild(avatar);
    }

    private static Control Space(float width) => new() { CustomMinimumSize = new Vector2(width, 0), MouseFilter = MouseFilterEnum.Ignore };

    public void ShowName(string name)
    {
        PlayerName = name;
        Refresh();
    }

    public void ShowBot(bool isBot)
    {
        _isBot = isBot;
        Refresh();
    }

    public void ShowHomes(int count) => _homes.Show(count);

    public void ShowTime(long leftMs) => _timer.ShowTime(leftMs);

    public void SetActive(bool active)
    {
        _timer.Visible = active;
        HudStyle.Sized(_name, active ? 48 : 62);
    }

    private void Refresh()
    {
        _letter.Text = HudStyle.FirstLetter(PlayerName);
        _name.Text = _isBot ? _localizer.Translate("matchview.enemy.bot", PlayerName) : PlayerName;
    }
}

using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The opponent: name, pawns in home and, only during their turn, the time left.</summary>
internal sealed partial class EnemyBanner : PanelContainer
{
    private readonly ILocalizer _localizer;
    private readonly Label _letter = HudStyle.Outlined(HudStyle.Text(62, HorizontalAlignment.Center), 14);
    private readonly Label _name = HudStyle.Outlined(HudStyle.Text(62), 14);
    private readonly TurnTimer _timer = new(46) { Visible = false };
    private readonly HomeRow _homes = new() { Alignment = BoxContainer.AlignmentMode.End };
    private bool _isBot;

    public EnemyBanner(ILocalizer localizer) => _localizer = localizer;

    public string PlayerName { get; private set; } = "";
    public bool IsActive => _timer.Visible;

    public override void _Ready()
    {
        ThemeTypeVariation = ThemeVariations.EnemyPanel;
        CustomMinimumSize = new Vector2(HudStyle.ContentWidth, 150);
        var row = HudStyle.Spaced(new HBoxContainer(), 26);
        AddChild(row);

        var avatar = new PanelContainer
        {
            ThemeTypeVariation = ThemeVariations.EnemyAvatarPanel,
            CustomMinimumSize = new Vector2(118, 114),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        avatar.AddChild(_letter);
        row.AddChild(avatar);

        var middle = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 0);
        middle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _name.ClipText = true;
        middle.AddChild(_name);
        middle.AddChild(_timer);
        row.AddChild(middle);
        row.AddChild(_homes);
    }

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
        _letter.Text = PlayerName.Length == 0 ? "" : System.Globalization.StringInfo.GetNextTextElement(PlayerName).ToUpperInvariant();
        _name.Text = _isBot ? _localizer.Translate("matchview.enemy.bot", PlayerName) : PlayerName;
    }
}

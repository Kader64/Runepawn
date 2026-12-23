using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One player: name, pawns in home and the time left in their turn.</summary>
internal sealed partial class PlayerBanner : PanelContainer
{
    private const int HurryMs = 5000;

    private readonly StyleBoxFlat _homeEmpty = HudStyle.Box(Palette.Night with { A = 0.55f }, radius: 17, margin: 0);
    private readonly StyleBoxFlat _homeFull = HudStyle.Box(Palette.Gold, radius: 17, margin: 0);
    private readonly StyleBoxFlat _activeBox;
    private readonly StyleBoxFlat _waitingBox;
    private readonly ILocalizer _localizer;
    private readonly Label _name = HudStyle.Text(46);
    private readonly Label _status = HudStyle.Text(34);
    private readonly Label _seconds = HudStyle.Text(46, HorizontalAlignment.Right);
    private readonly ProgressBar _time = new() { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 16), MaxValue = 1, Step = 0 };
    private readonly Panel[] _homes = [.. Enumerable.Range(0, Board.PawnsPerPlayer).Select(_ => new Panel { CustomMinimumSize = new Vector2(34, 34) })];

    public PlayerBanner(bool own, ILocalizer localizer)
    {
        _localizer = localizer;
        var (active, waiting) = (Palette.Player(own).Darkened(0.15f), Palette.Player(own).Darkened(0.5f));
        _activeBox = HudStyle.Box(active, border: Palette.Gold, borderWidth: 5);
        _waitingBox = HudStyle.Box(waiting, border: waiting, borderWidth: 5);
    }

    public string PlayerName { get; private set; } = "";
    public bool IsActive { get; private set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var column = HudStyle.Spaced(new VBoxContainer(), 6);
        AddChild(column);

        var row = HudStyle.Spaced(new HBoxContainer(), 14);
        column.AddChild(row);
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _name.ClipText = true;
        row.AddChild(_name);
        row.AddChild(_status);
        foreach (var home in _homes)
        {
            home.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(home);
        }
        _seconds.CustomMinimumSize = new Vector2(70, 0);
        row.AddChild(_seconds);
        column.AddChild(_time);

        ShowHomes(0);
        SetActive(false);
        ShowTime(0, 1);
    }

    public void ShowName(string name) => _name.Text = PlayerName = name;

    public void ShowBot(bool bot) => _status.Text = bot ? _localizer.Translate("matchview.banner.bot") : "";

    public void ShowHomes(int count)
    {
        for (var i = 0; i < _homes.Length; i++)
            _homes[i].AddThemeStyleboxOverride("panel", i < count ? _homeFull : _homeEmpty);
    }

    public void SetActive(bool active)
    {
        IsActive = active;
        AddThemeStyleboxOverride("panel", active ? _activeBox : _waitingBox);
    }

    public void ShowTime(long leftMs, long fullMs)
    {
        var left = IsActive ? Math.Max(0, leftMs) : 0;
        _time.MaxValue = Math.Max(1, fullMs);
        _time.Value = left;
        _time.Modulate = left < HurryMs ? Colors.White : new Color("ffe9a8");
        _seconds.Text = IsActive ? ((left + 999) / 1000).ToString() : "";
    }
}

using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

internal enum BannerState
{
    /// <summary>How many pawns are home, when there is nothing more important.</summary>
    Homes,
    /// <summary>What waits for the next turns of an opponent. The viewer's effects are next to the name instead.</summary>
    Effects,
    /// <summary>It is the player's turn.</summary>
    Time,
}

/// <summary>
/// A player during the match: the commander in a circle and a plate with two rows. The first one is the name, and the second one
/// shows the most important thing of the moment. A touch of the plate opens the list of effects, when there are any.
/// </summary>
internal sealed partial class PlayerBanner : Control
{
    /// <summary>The viewer's banner is larger and stands over the cards.</summary>
    private sealed record Measures(int Portrait, int Plate, int Name, int NameOutline, int Row, int Left, int Right, int Seconds);

    private static readonly Measures Own = new(OwnHeight, 176, TextSize.Button, 14, 56, 16, 32, TextSize.Screen);
    private static readonly Measures Opponent = new(OpponentHeight, OpponentHeight, TextSize.Note, 12, 40, 12, 20, TextSize.Heading);

    public const int OwnHeight = 232, OwnWidth = 680;
    public const int OpponentHeight = 152, OpponentWidth = 328;

    /// <summary>The same in every language, like the names of the bots from the server.</summary>
    private const string BotName = "Bot";

    /// <summary>The bar of the theme cannot be drawn this low without a scale.</summary>
    private const float TimeScale = 0.5f;
    /// <summary>The frame of the plate at the top, and with its lower edge at the bottom.</summary>
    private const int PlateTop = 6, PlateBottom = 14;
    /// <summary>Of the font size: what a line of capital letters takes.</summary>
    private const float Letters = 0.61f;
    /// <summary>Of the font size: how much lower than the middle of its line the middle of a capital letter is.</summary>
    private const float LettersDrop = 0.055f;
    /// <summary>The corners of the plates are cut by a little less than this.</summary>
    private const int HiddenCorner = 32;
    /// <summary>The viewer's effects next to the name, and the room which even the longest name leaves for them.</summary>
    private const int NameIcon = 48, NameIconsRoom = 3 * NameIcon + 2 * Spacing.Small;
    /// <summary>Of the height of their pictures: what the figure of a pawn and an effect take.</summary>
    private const float PawnFigure = 0.66f, EffectFigure = 0.88f;
    private const float PawnShape = 58 / 70f;
    /// <summary>A pawn that has just come home jumps this high, in parts of its picture, and shines.</summary>
    private const float HomeHop = 0.35f, HomeShine = 1.2f;
    /// <summary>How much larger the banner gets when the turn begins.</summary>
    private const float TurnScale = 1.05f;

    private readonly Measures _measures;
    private readonly Motion _turn = new(), _arrival = new();
    /// <summary><c>null</c> until the first state.</summary>
    private int? _homeCount;
    /// <summary>Pawns that came home while their row could not be seen.</summary>
    private int _arrived;
    private readonly PanelContainer _plate = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _name;
    private readonly TextureRect _bot;
    private readonly HBoxContainer _homes = HudStyle.Spaced(new HBoxContainer(), Spacing.Small);
    private readonly TextureRect[] _pawns;
    private readonly HBoxContainer _icons = HudStyle.Spaced(new HBoxContainer(), Spacing.Small);
    private readonly TurnTimer _timer;
    private readonly CardButton _touch = new() { Name = "Effects", FocusMode = FocusModeEnum.None, Visible = false };

    public PlayerBanner(SeatInfo player)
    {
        Player = player;
        _measures = player.Style.IsOwn ? Own : Opponent;
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(player.Style.IsOwn ? OwnWidth : OpponentWidth, _measures.Portrait);
        _plate.ThemeTypeVariation = player.Style.Banner;
        _name = HudStyle.Outlined(HudStyle.Text(_measures.Name), _measures.NameOutline);
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsisForce;
        _name.Text = player.Name;
        _bot = Look.Picture(Look.Ui(UiNames.IconBot), default);
        _bot.Visible = false;
        // Four pawns are as wide as the effects that fit there.
        var height = _measures.Row;
        _pawns = [.. Enumerable.Range(0, Board.PawnsPerPlayer).Select(_ => Look.Symbol(null, new Vector2(Mathf.Floor(height * PawnShape) - (player.Style.IsOwn ? 0 : 4), height)))];
        foreach (var pawn in _pawns) _homes.AddChild(pawn);
        _timer = new TurnTimer(_measures.Seconds) { Scale = Vector2.One * TimeScale };
    }

    public SeatInfo Player { get; }
    public RoundPortrait Portrait { get; } = new();
    public IReadOnlyList<PlayerEffect> Effects { get; private set; } = [];
    public bool IsActive { get; private set; }
    public BannerState State => IsActive ? BannerState.Time : Effects.Count > 0 && !Player.Style.IsOwn ? BannerState.Effects : BannerState.Homes;

    /// <summary>The player wants to read what the effects do.</summary>
    public event Action? Pressed;

    public override void _Ready()
    {
        foreach (var part in new Control[] { _plate, _name, _bot, _homes, _icons, _timer, _touch, Portrait }) AddChild(part);
        AddChild(_turn);
        AddChild(_arrival);
        _touch.Pressed += () => Pressed?.Invoke();
        Portrait.Show(null, Player.Style.Rim);
        ShowPictures(0);
        Resized += () => { ShowIcons(); Arrange(); };
        ShowIcons();
        Update();
    }

    public void ShowCommander(CommanderId commander) => Portrait.Show(commander, Player.Style.Rim);

    public void ShowHomes(int count)
    {
        if (count == _homeCount) return;
        _arrived = _homeCount is { } before && count > before ? _arrived + count - before : 0;
        _homeCount = count;
        ShowPictures(count);
        CelebrateHomes();
    }

    /// <summary>The turn of this player begins.</summary>
    public void Pulse() => _turn.Pulse(this, TurnScale);

    /// <summary>The pawns that have just come home jump and shine, as soon as the player can see them.</summary>
    private void CelebrateHomes()
    {
        if (_arrived == 0 || !_homes.Visible || _homeCount is not { } count) return;
        var pawns = _pawns[Math.Max(0, count - _arrived)..count];
        _arrived = 0;
        _arrival.Play(Motion.PulseSeconds, t =>
        {
            foreach (var pawn in pawns)
            {
                Motion.Shift(pawn, Vector2.Up * HomeHop * pawn.Size.Y * Motion.Bump(t), 1 + HomeHop * Motion.Bump(t));
                var light = 1 + HomeShine * Motion.Bump(t);
                pawn.Modulate = new Color(light, light, light);
            }
        });
    }

    private void ShowPictures(int count)
    {
        for (var i = 0; i < _pawns.Length; i++)
            _pawns[i].Texture = Look.Ui(i < count ? Player.Style.HomeIcon : UiNames.IconPawnNotHome);
    }

    public void ShowEffects(IReadOnlyList<PlayerEffect> effects)
    {
        if (effects.SequenceEqual(Effects)) return;
        Effects = effects;
        ShowIcons();
        Update();
    }

    /// <param name="isStandIn">A bot plays for a player who is away or left. A bot from the start needs no such note.</param>
    public void ShowBot(bool isStandIn)
    {
        _bot.Visible = isStandIn;
        _name.Text = isStandIn ? BotName : Player.Name;
        ShowIcons();
        Arrange();
    }

    /// <summary>How long the player whom the bot replaces may still return.</summary>
    public void ShowReturnTime(long leftMs)
    {
        // Three opponents have narrow banners, so the time takes the place of the sign.
        if (_bot.Visible)
        {
            _bot.Visible = false;
            Arrange();
        }
        _name.Text = $"{BotName} {Clock(leftMs)}";
    }

    /// <summary>Minutes and seconds, rounded up.</summary>
    public static string Clock(long leftMs) => $"{(leftMs + 999) / 60_000}:{(leftMs + 999) / 1000 % 60:00}";

    public void ShowTime(long leftMs) => _timer.ShowTime(leftMs);

    public void SetActive(bool active)
    {
        IsActive = active;
        Update();
    }

    private void Update()
    {
        _timer.Visible = State == BannerState.Time;
        _icons.Visible = Player.Style.IsOwn || State == BannerState.Effects;
        _homes.Visible = State == BannerState.Homes;
        _touch.Visible = Effects.Count > 0;
        Arrange();
        CelebrateHomes();
    }

    /// <summary>What is really seen of the second row, so the spaces around it are equal in every state.</summary>
    private float RowHeight => State switch
    {
        BannerState.Time => _measures.Seconds * TimeScale * Letters,
        BannerState.Homes => _pawns[0].CustomMinimumSize.X / PawnShape * PawnFigure,
        _ => _measures.Row * EffectFigure,
    };

    private float ContentWidth => Size.X - _measures.Portrait - _measures.Left - _measures.Right;

    /// <summary>The part of the first row without the sign of a bot.</summary>
    private float FirstRowWidth => ContentWidth - (_bot.Visible ? _measures.Name + Spacing.Small : 0);

    /// <summary>The whole name, or as much of it as the effects next to it allow.</summary>
    private float NameWidth
    {
        get
        {
            if (!Player.Style.IsOwn || Effects.Count == 0) return FirstRowWidth;
            return Mathf.Min(NameTextWidth + 1, FirstRowWidth - Spacing.Label - NameIconsRoom);
        }
    }

    private float NameTextWidth => Mathf.Ceil(_name.GetThemeFont("font").GetStringSize(_name.Text, fontSize: _measures.Name).X);

    private void ShowIcons()
    {
        Look.Clear(_icons);
        var (size, width) = Player.Style.IsOwn ? (NameIcon, FirstRowWidth - NameWidth - Spacing.Label) : (_measures.Row, ContentWidth);
        foreach (var icon in EffectIcon.Row(Effects, size, width)) _icons.AddChild(icon);
    }

    private void Arrange()
    {
        var side = _measures.Portrait;
        var top = (side - _measures.Plate) / 2f;
        (Portrait.Position, Portrait.Size) = (Vector2.Zero, Vector2.One * side);
        // Its edges reach the middle of the portrait, and the cut corners are hidden behind it.
        var start = side / 2f - HiddenCorner;
        (_plate.Position, _plate.Size) = (new Vector2(start, top), new Vector2(Size.X - start, _measures.Plate));
        (_touch.Position, _touch.Size) = (new Vector2(side, top), new Vector2(Size.X - side, _measures.Plate));

        // The same space above, between and below the rows.
        var letters = _measures.Name * Letters;
        var gap = (_measures.Plate - PlateTop - PlateBottom - letters - RowHeight) / 3;
        var (left, width) = (side + _measures.Left, ContentWidth);
        var line = _name.GetThemeFont("font").GetHeight(_measures.Name);
        (_name.Position, _name.Size) = (new Vector2(left, top + PlateTop + gap + (letters - line) / 2 - _measures.Name * LettersDrop), new Vector2(NameWidth, line));
        (_bot.Position, _bot.Size) = (new Vector2(left + Mathf.Min(NameTextWidth + Spacing.Small, width - _measures.Name), top + PlateTop + gap + (letters - _measures.Name) / 2), Vector2.One * _measures.Name);

        var row = top + PlateTop + gap + letters + gap;
        (_homes.Position, _homes.Size) = (new Vector2(left, row + (RowHeight - _measures.Row) / 2), new Vector2(width, _measures.Row));
        (_icons.Position, _icons.Size) = Player.Style.IsOwn
            ? (new Vector2(left + NameWidth + Spacing.Label, top + PlateTop + gap + (letters - NameIcon) / 2), new Vector2(FirstRowWidth - NameWidth - Spacing.Label, NameIcon))
            : (_homes.Position, _homes.Size);
        var time = _timer.GetCombinedMinimumSize().Y;
        (_timer.Position, _timer.Size) = (new Vector2(left, row + (RowHeight - time * TimeScale) / 2), new Vector2(width / TimeScale, time));
    }
}

using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>All panels over the board. Reports what the player pressed and shows what the session tells it.</summary>
internal sealed partial class MatchHud : Control, IMatchHud
{
    /// <summary>The panel with the cards: the usual one, and the one of short phones.</summary>
    private const int PanelHeight = 432, LowPanelHeight = 384;
    private const int PanelEdge = 40, LowPanelEdge = 24;
    /// <summary>Shorter screens give everything they can to the board.</summary>
    private const int LowScreen = 1860;
    /// <summary>The viewer's banner stands this much over the panel.</summary>
    private const int BannerRaise = Spacing.Parts;
    /// <summary>Height that the board needs to be as wide as the screen of a phone.</summary>
    private const int SmallestBoard = 754;
    private static readonly Vector2 IconSize = new(64, 64);
    /// <summary>The bar with messages may lie on the wall of the board.</summary>
    private const int MessageOverlap = 18;

    private readonly ILocalizer _localizer;
    private readonly Func<long> _now;
    private readonly TurnInput _input;

    private readonly OpponentRow _opponents = new();
    private readonly RoundLine _round;
    private readonly MessageBar _messages = new();
    private readonly PanelContainer _controls = new() { ThemeTypeVariation = ThemeVariations.ControlsPanel, MouseFilter = MouseFilterEnum.Stop };
    /// <summary>The banner, the die and the button of the turn, over the panel.</summary>
    private readonly Control _ownRow = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly TurnSlot _slot;
    private readonly CardRow _cards = new();
    private readonly PawnCard _card;
    private readonly EffectSheet _effects;
    private readonly TouchButton _wholeBoard = new() { FocusMode = FocusModeEnum.None, Visible = false };
    private PlayerBanner? _own;
    private CommanderButton? _commander;
    private readonly IntroOverlay _intro;
    private readonly MessageWindow _message = new();
    private readonly ResultOverlay _result = new();
    private readonly TouchButton _openMenu = new() { Name = "OpenMenu", FocusMode = FocusModeEnum.None };
    private readonly MenuWindow _menu;
    private readonly LeaveWindow _leave = new();
    private readonly FinishedWindow _finished;
    private readonly DisconnectedWindow _disconnected;
    private readonly LastPlayerWindow _last = new();
    /// <summary>The player has decided to play on against the bots.</summary>
    private bool _playsOn;
    /// <summary>The player has already decided to watch the others.</summary>
    private bool _finishedShown;

    private long? _offlineSince;
    private BarMessage? _news;
    private long _newsEndsAt;

    private GameView? _view;
    private CatalogResponse? _catalog;
    private IReadOnlyList<MatchSeat> _seats = [];
    private int _viewerSeat;
    private long _turnEndsAt;
    private long? _warningEndsAt;
    private bool _botPlaysForViewer;
    /// <summary>When the players who are away can no longer return, by their seats.</summary>
    private readonly Dictionary<int, long> _returnEndsAt = [];
    private bool _isReturnTimeOver;
    private int? _activeSeat;
    /// <summary>Thrown already, but the state after it has not come yet.</summary>
    private int? _rolled;
    /// <summary>Stays while the moves which explain it are no longer legal.</summary>
    private string _rollCaption = "";
    /// <summary>The seat whose effects are being read.</summary>
    private int? _effectsOf;
    /// <summary>Why the window about the disconnection is open.</summary>
    private AbsenceReason? _absence;

    private enum AbsenceReason { Offline, Bot }

    /// <param name="isBoardPrepared">The players slide in only then.</param>
    public MatchHud(ILocalizer localizer, Timeline timeline, TurnInput input, ISettingsStore? settings, Func<long> now, Func<bool> isBoardPrepared)
    {
        (_localizer, _input, _now) = (localizer, input, now);
        _round = new RoundLine(localizer);
        _slot = new TurnSlot(timeline);
        _card = new PawnCard(localizer, Translate);
        _effects = new EffectSheet(localizer);
        _intro = new IntroOverlay(timeline, localizer, isBoardPrepared);
        _menu = new MenuWindow(settings);
        _finished = new FinishedWindow(localizer);
        _disconnected = new DisconnectedWindow(localizer);
    }

    public event Action<GameAction>? ActionChosen;
    /// <summary>The selection changed, so the marks on the board must change too.</summary>
    public event Action? SelectionChanged;
    public event Action? PresenceConfirmed;
    /// <summary>The viewer did not return in time.</summary>
    public event Action? ReturnTimePassed;
    public event Action? RetryPressed;
    /// <summary>The match is over for the player, who goes back to the menu.</summary>
    public event Action? Left;
    /// <summary>The player wants to leave a match that is still going on.</summary>
    public event Action? LeaveConfirmed;
    /// <summary>Everybody else has left, and the player takes the win now.</summary>
    public event Action? FinishConfirmed;

    public event Action? WholeBoardPressed;
    /// <summary>The viewer's die is thrown. <c>true</c> when the 6 was guaranteed.</summary>
    public event Action<bool>? DieThrown;

    /// <summary>The part of the screen that is free for the board, in viewport pixels.</summary>
    public (float Top, float Bottom) FreeArea
    {
        get
        {
            var bottom = _ownRow.GetGlobalRect().Position.Y - Spacing.Small / 2f;
            // On the shortest screens the board keeps its size, and the messages lie on its wall.
            return (Mathf.Max(_opponents.GetGlobalRect().End.Y, Mathf.Min(_messages.GetGlobalRect().End.Y - MessageOverlap, bottom - SmallestBoard)), bottom);
        }
    }

    public OpponentRow Opponents => _opponents;
    public RoundLine Round => _round;
    public CardRow Cards => _cards;
    public PlayerBanner? Own => _own;
    public CommanderButton? Commander => _commander;
    public TurnSlot Slot => _slot;
    public EffectSheet Effects => _effects;
    public PawnCard Card => _card;
    public MessageWindow Message => _message;
    public ResultOverlay Result => _result;
    public Button OpenMenu => _openMenu;
    public MenuWindow Menu => _menu;
    public LeaveWindow Leave => _leave;
    public FinishedWindow Finished => _finished;
    public Button WholeBoard => _wholeBoard;
    /// <summary>The only place for texts over the board.</summary>
    public MessageBar Messages => _messages;
    public DisconnectedWindow Disconnected => _disconnected;
    public LastPlayerWindow LastPlayer => _last;
    public bool IsWarningVisible => _warningEndsAt is not null;

    // Before any button is inside the tree, so the ones added later are heard too.
    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        foreach (var part in new Control[] { _messages, _opponents, _round, _wholeBoard, _openMenu, _controls, _ownRow, _cards, _card, _effects }) AddChild(part);
        _ownRow.AddChild(_slot);
        (_slot.Position, _slot.Size) = (new Vector2(Spacing.ScreenContent - TurnSlot.Width, (PlayerBanner.OwnHeight - TurnSlot.Height) / 2f), new Vector2(TurnSlot.Width, TurnSlot.Height));
        foreach (var (button, icon) in new[] { (_wholeBoard, UiNames.IconWholeBoard), (_openMenu, UiNames.IconMenu) })
        {
            button.CustomMinimumSize = HudStyle.MenuButton;
            // The lower edge of the button is thicker.
            button.AddChild(Look.Picture(Look.Ui(icon), new Rect2((HudStyle.MenuButton - IconSize) / 2 + Vector2.Up * 4, IconSize)));
        }

        foreach (var overlay in Overlays) AddChild(overlay);
        foreach (var window in Windows)
        {
            // This control already keeps clear of the camera hole and the system bars.
            window.SafeArea = _ => GetGlobalRect();
            AddChild(window);
        }

        Resized += Arrange;
        Arrange();

        _slot.Roll.Pressed += () => Choose(_input.Roll);
        _slot.EndTurn.Pressed += () => Choose(_input.EndTurn);
        _slot.Cancel.Pressed += () => { _input.ClearSelection(); Refresh(); };
        _cards.PawnPressed += pawn => Choose(_input.TapPawn(pawn));
        _opponents.Pressed += OpenEffects;
        _effects.Closed += CloseEffects;
        _wholeBoard.Pressed += () => WholeBoardPressed?.Invoke();
        _card.UsePressed += UseSelected;
        _card.MovePressed += () => Choose(_input.SelectedMove);
        _card.CurePressed += () => Choose(_input.SelectedCure);
        _card.ClosePressed += () => { _input.ClearSelection(); Refresh(); };
        _openMenu.Pressed += _menu.Open;
        _menu.LeavePressed += AskToLeave;
        _leave.LeaveConfirmed += () => LeaveConfirmed?.Invoke();
        _finished.LeavePressed += () => LeaveConfirmed?.Invoke();
        _last.FinishPressed += () => FinishConfirmed?.Invoke();
        _last.PlayOnPressed += () => _playsOn = true;
        _disconnected.ReturnPressed += () => PresenceConfirmed?.Invoke();
        _message.Left += () => Left?.Invoke();
        _message.RetryPressed += () => RetryPressed?.Invoke();
        _result.Left += () => Left?.Invoke();
        Refresh();
    }

    public override void _Process(double delta)
    {
        var left = _turnEndsAt - _now();
        _own?.ShowTime(left);
        _opponents.ShowTime(left);
        ShowReturnTime();
        ShowAbsence();
        ShowMessage();
    }

    private void ShowReturnTime()
    {
        foreach (var (seat, endsAt) in _returnEndsAt)
        {
            var left = Math.Max(0, endsAt - _now());
            if (seat == _viewerSeat && _isReturnTimeOver) left = 0;
            if (seat == _viewerSeat) _disconnected.ShowTime(left);
            else Banner(seat)?.ShowReturnTime(left);
        }
        _isReturnTimeOver = true;
        // The server decides, and its message takes a moment.
        if (!_returnEndsAt.TryGetValue(_viewerSeat, out var ends) || _now() < ends) return;
        // Asks again until the match is over here too.
        _returnEndsAt[_viewerSeat] = _now() + 1000;
        ReturnTimePassed?.Invoke();
    }

    /// <summary>
    /// Any touch during the warning shows that the player is here. The touch still does what it was meant for, e.g. rolls the die.
    /// </summary>
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true } && IsWarningVisible && _offlineSince is null && !_message.Visible && !_result.Visible)
            PresenceConfirmed?.Invoke();
    }

    /// <summary>Sends the action, or only redraws when the tap changed the selection.</summary>
    public void Choose(GameAction? action)
    {
        _effectsOf = null;
        if (action is not null)
        {
            _input.ClearSelection();
            ActionChosen?.Invoke(action);
        }
        Refresh();
    }

    /// <summary>The Use button on the open card.</summary>
    public void UseSelected() => Choose(_input.UseSelected());

    public void ShowSeats(IReadOnlyList<MatchSeat> seats, int viewerSeat)
    {
        (_seats, _viewerSeat) = (seats, viewerSeat);
        if (_own?.Player != Info(viewerSeat)) BuildOwn(Info(viewerSeat));
        _opponents.ShowSeats([.. Enumerable.Range(1, seats.Count - 1).Select(turn => (viewerSeat + turn) % seats.Count).Select(seat => (seat, Info(seat)))]);
        // The place of the menu button depends on the number of opponents.
        Arrange();
        foreach (var seat in seats)
        {
            ShowController(seat.Seat, seat.Controller, seat.ReturnTimeLeftMs);
        }
    }

    private void BuildOwn(SeatInfo player)
    {
        _own?.QueueFree();
        _own = new PlayerBanner(player) { Size = new Vector2(PlayerBanner.OwnWidth, PlayerBanner.OwnHeight) };
        _own.Pressed += () => OpenEffects(_viewerSeat);
        _ownRow.AddChild(_own);
        _ownRow.MoveChild(_own, 0);
        _commander = new CommanderButton(_own.Portrait) { Size = Vector2.One * PlayerBanner.OwnHeight };
        _commander.Pressed += () => Choose(_input.PressCommander());
        _own.AddChild(_commander);
        _own.SetActive(_activeSeat == _viewerSeat);
    }

    public void ShowCatalog(CatalogResponse catalog)
    {
        _catalog = catalog;
        Refresh();
    }

    public Task ShowIntroAsync(int startingSeat, CancellationToken cancellation) =>
        _intro.PlayAsync(
            [.. Enumerable.Range(0, _seats.Count).Select(turn => Info((_viewerSeat + turn) % _seats.Count))],
            (startingSeat - _viewerSeat + _seats.Count) % _seats.Count, cancellation);

    public void ShowActiveSeat(int seat)
    {
        var isNew = _activeSeat is not null && _activeSeat != seat;
        SetActiveSeat(seat);
        if (isNew && seat != _viewerSeat) Announce("matchview.turn.opponent", Info(seat).Name);
        ShowSlot();
    }

    private void SetActiveSeat(int seat)
    {
        if (seat != _activeSeat) _rolled = null;
        _activeSeat = seat;
        // Nobody has a time once the match is over.
        _own?.SetActive(seat == _viewerSeat);
        _opponents.ShowActiveSeat(seat);
    }

    public async Task RollDiceAsync(int value, bool isSure, CancellationToken cancellation)
    {
        _rolled = value;
        _slot.Show(_slot.Die);
        DieThrown?.Invoke(isSure);
        await _slot.Die.RollAsync(value, cancellation);
    }

    public bool ShowRound(int round)
    {
        // The view of the state before this turn. Its limits are the same during the whole match.
        if (_view is not { } view || round == _round.Shown.Round) return false;
        _round.Show(RoundInfo.Of(round, view.DoubleMovesFromRound, view.LastRound));
        var news = round == view.LastRound ? "matchview.event.last_round"
            : round == view.DoubleMovesFromRound ? "matchview.event.double_moves"
            : null;
        if (news is null) return false;
        Announce(news);
        return true;
    }

    public void ShowState(GameView view, IReadOnlyList<LegalAction> legalActions, long turnEndsAt)
    {
        if (view != _view)
        {
            // The view is the truth, also after an animation which was broken off.
            (_rolled, _rollCaption) = (null, "");
            SetActiveSeat(view.ActiveSeat);
        }
        if (legalActions.Count > 0) _rollCaption = RollCaption.Of(view, legalActions);
        // The player has something to decide now, so the list is no longer in the way.
        if (_input.LegalActions.Count == 0 && legalActions.Count > 0) _effectsOf = null;
        (_view, _turnEndsAt) = (view, turnEndsAt);
        _input.Update(view, legalActions);
        _round.Show(RoundInfo.Of(view));
        foreach (var seat in view.Seats)
        {
            var banner = Banner(seat.Seat);
            if (seat.Seat != view.ViewerSeat) banner?.ShowCommander(seat.Commander);
            banner?.ShowHomes(seat.Pawns.Count(p => p.Location.Zone == PawnZone.Home));
            banner?.ShowEffects(PlayerEffect.Of(seat));
        }
        ShowFinished(view);
        Refresh();
    }

    private PlayerBanner? Banner(int seat) => seat == _viewerSeat ? _own : _opponents.Panels.GetValueOrDefault(seat);

    public void Announce(string key, params object[] args) =>
        ShowNews(new BarMessage(args.Length == 0 ? Translate(key) : _localizer.Translate(key, args)));

    public void ShowFinished(int seat)
    {
        // A duel ends at once, and the result says it. The viewer gets a window.
        if (_seats.Count <= Board.MinPlayers || seat == _viewerSeat) return;
        Announce("matchview.event.finished", Info(seat).Name);
    }

    public void ShowError(ErrorCode error) => ShowNews(new BarMessage(Translate("error." + error), Tone: MessageTone.Problem));

    public void ShowInactivityWarning(long? endsAt)
    {
        _warningEndsAt = endsAt;
        ShowMessage();
    }

    public void ShowController(int seat, SeatController controller, int? returnTimeLeftMs)
    {
        if (seat == _viewerSeat) _isReturnTimeOver = false;
        if (returnTimeLeftMs is { } left) _returnEndsAt[seat] = _now() + left;
        else _returnEndsAt.Remove(seat);
        _seats = [.. _seats.Select(s => s.Seat == seat ? s with { Controller = controller, ReturnTimeLeftMs = returnTimeLeftMs } : s)];
        ShowLastPlayer();
        if (seat != _viewerSeat)
        {
            Banner(seat)?.ShowBot(controller == SeatController.Bot && !_seats.First(s => s.Seat == seat).IsBot);
            return;
        }
        _botPlaysForViewer = controller == SeatController.Bot;
        ShowAbsence();
    }

    /// <summary>There were other players and none of them can return.</summary>
    private bool IsLastPlayer
    {
        get
        {
            var others = _seats.Where(s => s.Seat != _viewerSeat).ToList();
            return others.Any(s => !s.IsBot) && others.All(s => s is { Controller: SeatController.Bot, ReturnTimeLeftMs: null });
        }
    }

    private void ShowLastPlayer()
    {
        if (!IsLastPlayer || _playsOn || _last.Visible || _absence is not null || _message.Visible || _result.Visible) return;
        CloseWindows();
        _last.Open(isDuel: _seats.Count == Board.MinPlayers);
    }

    public void ShowOnline(bool online)
    {
        _offlineSince = online ? null : _offlineSince ?? _now();
        ShowAbsence();
    }

    /// <summary>A message at once, and the window after a longer break or when the bot plays. A result and a problem have their own windows.</summary>
    private void ShowAbsence()
    {
        var isOver = _message.Visible || _result.Visible;
        // Nothing more can happen to a player who already has a place.
        var isPlaying = _seats.Count > 0 && _view?.FinishedSeats.Contains(_viewerSeat) != true;
        var isLong = _now() - _offlineSince >= MatchTuning.OfflineWindowMs;
        AbsenceReason? reason = isOver || !isPlaying ? null
            : isLong ? AbsenceReason.Offline
            : _botPlaysForViewer ? AbsenceReason.Bot : null;

        ShowMessage();
        if (reason == _absence) return;
        _absence = reason;
        if (reason is null)
        {
            _disconnected.Close();
            ShowLastPlayer();
            return;
        }
        CloseWindows();
        _disconnected.Open(isOffline: reason == AbsenceReason.Offline);
    }

    /// <summary>The way back is there only while the board is enlarged.</summary>
    public void ShowZoomed(bool zoomed)
    {
        _wholeBoard.Visible = zoomed;
        KeepMessagesClear();
    }

    /// <summary>The menu button of a match of four and the way back to the whole board stand on the bar.</summary>
    private void KeepMessagesClear() =>
        _messages.Sides = _wholeBoard.Visible || !_opponents.HasRoomForMenu ? HudStyle.MenuButton.X + Spacing.Label : 0;

    public void ShowProblem(MatchProblem? problem, ErrorCode? error = null, int blockedForMs = 0)
    {
        var detail = error is null ? "" : _localizer.Translate("error." + error);
        switch (problem)
        {
            case null:
                _message.Close();
                break;
            case MatchProblem.LoadFailed:
                CloseWindows();
                _message.Open("matchview.problem.load", detail, canRetry: true);
                break;
            case MatchProblem.EndedWhileAway:
                CloseWindows();
                _message.Open("matchview.problem.ended", _localizer.Translate("matchview.problem.ended_text"),
                    penalty: blockedForMs > 0 ? _localizer.Translate("matchview.problem.penalty", (blockedForMs + 59_999) / 60_000) : "");
                break;
        }
    }

    public void ShowResult(IReadOnlyList<int> places, MatchEndReason reason)
    {
        CloseWindows();
        if (places.Count == 0 || _view is null)
        {
            _message.Open("matchview.result.aborted", _localizer.Translate("matchview.result.aborted_text"));
            return;
        }

        var duel = places.Count == 2;
        var place = PlaceOf(places, _viewerSeat);
        var look = place == 1 ? ResultLook.Victory : place == places.Count ? ResultLook.Defeat : ResultLook.Place;
        var winner = Info(places[0]).Name;
        // A player who left is last, so the match can end while the player before them still has pawns on the way.
        var text = _botPlaysForViewer ? _localizer.Translate("matchview.result.away_text")
            : look != ResultLook.Defeat && Homes(_viewerSeat) == Board.PawnsPerPlayer ? _localizer.Translate("matchview.result.won_text")
            : reason == MatchEndReason.RoundLimit ? look == ResultLook.Victory
                ? _localizer.Translate("matchview.result.limit_won_text")
                : _localizer.Translate("matchview.result.limit_text", winner)
            : look != ResultLook.Defeat && reason == MatchEndReason.PlayersLeft ? _localizer.Translate("matchview.result.won_left_text")
            : duel || look != ResultLook.Defeat ? _localizer.Translate("matchview.result.lost_text", winner)
            : _localizer.Translate("matchview.result.lost_place_text", _localizer.Translate($"matchview.place.{place}"), winner);
        // The player's own pawns stand on the podium, unless somebody else took it from them.
        var shown = look == ResultLook.Defeat ? places[0] : _viewerSeat;
        // Two players keep their order, so the own row is always in the same place.
        var rows = duel ? [_viewerSeat, 1 - _viewerSeat] : places;
        _result.Open(
            look,
            look switch
            {
                ResultLook.Victory => "matchview.result.won",
                ResultLook.Defeat => "matchview.result.lost",
                _ => $"matchview.place.{place}",
            },
            text,
            _view.Seats.First(s => s.Seat == shown).Pawns.Select(p => p.Type),
            Info(shown).Style.Color,
            [.. rows.Select(seat => new ResultPlayer(Info(seat), Homes(seat), duel ? null : PlaceOf(places, seat), reason == MatchEndReason.RoundLimit ? TilesLeft(seat) : null))]);
    }

    /// <summary>Closes the window that is open, or opens the menu. A place waits for the player's choice.</summary>
    public void PressBack()
    {
        if (_finished.Visible || _disconnected.Visible || _last.Visible) return;
        if (_leave.Visible || _menu.Visible) CloseWindows();
        else if (!_intro.Visible && !_message.Visible && !_result.Visible) _menu.Open();
    }

    /// <summary>They cover the whole screen, the later ones on top.</summary>
    private Control[] Overlays => [_intro, _result];
    /// <summary>Above the overlays.</summary>
    private SheetWindow[] Windows => [_finished, _menu, _leave, _last, _disconnected, _message];

    private void CloseWindows()
    {
        foreach (var window in new SheetWindow[] { _finished, _menu, _leave, _last }) window.Close();
    }

    private void AskToLeave()
    {
        _menu.Close();
        if (_view?.FinishedSeats.Contains(_viewerSeat) == true)
        {
            // The player has a place already, so there is nothing to lose.
            LeaveConfirmed?.Invoke();
            return;
        }
        if (IsLastPlayer)
        {
            // Nothing to lose here either, so the same choice comes back.
            _playsOn = false;
            ShowLastPlayer();
            return;
        }
        var others = _seats.Where(s => s.Seat != _viewerSeat).ToList();
        _leave.Open(
            others.Count == 1 ? _localizer.Translate("matchview.leave.opponent_wins") : _localizer.Translate($"matchview.leave.place_{_seats.Count}"),
            penalty: others.Any(s => !s.IsBot));
    }

    /// <summary>Opens once, when the player gets a place and at least two others still play.</summary>
    private void ShowFinished(GameView view)
    {
        var place = PlaceOf(view.FinishedSeats, _viewerSeat);
        var playing = view.Seats.Count - view.FinishedSeats.Count;
        if (_finishedShown || place == 0 || playing < 2) return;
        _finishedShown = true;
        CloseWindows();
        _finished.Open(place, playing);
    }

    private SeatInfo Info(int seat)
    {
        var info = _seats.First(s => s.Seat == seat);
        return new SeatInfo(info.Player.DisplayName, info.IsBot, SeatStyle.Of(seat, _viewerSeat, _seats.Count));
    }

    /// <summary>From 1. Zero when the seat is not on the list.</summary>
    private static int PlaceOf(IReadOnlyList<int> places, int seat) => places.ToList().IndexOf(seat) + 1;

    private int Homes(int seat) =>
        _view?.Seats.First(s => s.Seat == seat).Pawns.Count(p => p.Location.Zone == PawnZone.Home) ?? 0;

    /// <summary>How far the pawns of a player still are from home, which decides between players with the same number of pawns there.</summary>
    private string? TilesLeft(int seat)
    {
        // A pawn in the start base also has to come out.
        var tiles = _view!.Seats.First(s => s.Seat == seat).Pawns.Sum(p => Board.HomeSteps - (p.Steps ?? -1));
        return tiles == 0 ? null : _localizer.Translate(Plurals.Key("matchview.result.tiles", tiles), tiles);
    }

    private string Translate(string key) => CatalogTexts.Readable(key, _localizer.Translate(key));

    private PawnSetId? SetOf(PawnTypeId pawn) => _catalog?.Sets.FirstOrDefault(set => set.Pawns.Contains(pawn))?.Id;

    /// <summary>The effects of a player with their descriptions, in the place of the cards.</summary>
    public void OpenEffects(int seat)
    {
        _input.ClearSelection();
        // The same touch again closes the list.
        _effectsOf = _effectsOf == seat ? null : seat;
        Refresh();
    }

    private void CloseEffects()
    {
        _effectsOf = null;
        Refresh();
    }

    private void Refresh()
    {
        SelectionChanged?.Invoke();
        (_cards.Visible, _card.Visible, _effects.Visible) = (true, false, false);
        if (_view is null) return;

        var seat = _view.Seats.First(s => s.Seat == _viewerSeat);
        _cards.Update(seat, _input, SetOf);
        _commander?.Show(
            new CommanderState(seat.Commander, UiNames.PortraitBlue, seat.CommanderUsesLeft, _catalog?.Commanders.FirstOrDefault(c => c.Id == seat.Commander)?.Uses,
                seat.CommanderCooldownTurns is not null, seat.CommanderCooldownLeft),
            _input.CanUseCommander);
        ShowSlot();
        ShowMessage();

        if (_effectsOf is { } reader && Banner(reader)?.Effects is { Count: > 0 } effects)
        {
            _effects.Show(effects, effect => effect.Pawn is { } pawn ? Translate(CatalogTexts.PawnName(pawn)) : null);
            (_cards.Visible, _effects.Visible) = (false, true);
        }
        // While a target is chosen, the cards show who is acting, and the message and the button say the rest.
        else if (_input is { Selected: { } selected, IsChoosing: false })
        {
            var pawn = _view.Seats.SelectMany(s => s.Pawns).First(p => p.Pawn == selected);
            _card.Update(pawn, SetOf(pawn.Type), _catalog?.Pawns.FirstOrDefault(p => p.Id == pawn.Type), _input);
            (_cards.Visible, _card.Visible) = (false, true);
        }
    }

    /// <summary>What stands next to the viewer's banner.</summary>
    private void ShowSlot()
    {
        if (_view is not { } view || _activeSeat != _viewerSeat || view.Phase == TurnPhase.Finished || view.FinishedSeats.Contains(_viewerSeat))
        {
            _slot.Show(null);
            return;
        }
        // The turn has just begun, so the state still belongs to the player before.
        var isOwnState = view.ActiveSeat == _viewerSeat;
        if (_input.IsChoosing) _slot.Show(_slot.Cancel);
        else if (_rolled is null && _input.EndTurn is not null) _slot.Show(_slot.EndTurn);
        else if ((_rolled ?? (isOwnState ? view.Roll : null)) is { } roll)
        {
            _slot.Die.ShowValue(roll, _rollCaption);
            _slot.Show(_slot.Die);
        }
        else if (!isOwnState || view.Phase == TurnPhase.BeforeRoll)
        {
            _slot.Die.ShowWaiting(_input.Roll is null ? "" : _localizer.Translate("matchview.turn.touch_die"));
            _slot.Show(_slot.Die, canRoll: _input.Roll is not null);
        }
        else _slot.Show(null);
    }

    private void ShowNews(BarMessage news)
    {
        (_news, _newsEndsAt) = (news, _now() + (long)(MatchTuning.AnnouncementSeconds * 1000));
        ShowMessage();
    }

    /// <summary>A problem is more important than what has just happened, and that is more important than what to do next.</summary>
    private void ShowMessage()
    {
        if (_news is not null && _now() >= _newsEndsAt) _news = null;
        var isOver = _message.Visible || _result.Visible || _disconnected.Visible;
        _messages.Show(isOver ? null : Problem() ?? _news ?? Decision());
    }

    private BarMessage? Problem() =>
        _offlineSince is not null ? new BarMessage(_localizer.Translate("matchview.offline.title"), _localizer.Translate("matchview.offline.text"), MessageTone.Problem)
        : _warningEndsAt is { } endsAt ? new BarMessage(_localizer.Translate("matchview.warning.title"),
            _localizer.Translate("matchview.warning.countdown", Math.Max(0, (endsAt - _now() + 999) / 1000)), MessageTone.Problem)
        : null;

    private BarMessage? Decision()
    {
        if (_view is not { } view || _input.LegalActions.Count == 0) return null;
        if (_input.IsOrdering)
            return Say(_input.Ordered is null ? "matchview.turn.order_pawn" : "matchview.hint.target",
                Translate(CatalogTexts.CommanderName(view.Seats.First(s => s.Seat == _viewerSeat).Commander)));
        if (_input.IsTargeting) return Say("matchview.hint.target", AbilityName(view));
        if (_input.Roll is not null) return Say("matchview.action.roll", SureSix(view));
        if (_input.EndTurn is not null)
            return Say("matchview.turn.after_move", view.Phase == TurnPhase.ChooseMove ? _localizer.Translate("matchview.turn.no_move", view.Roll ?? 0) : "");
        return _input.OnlyMove is not null ? Say("matchview.turn.only_move") : Say("matchview.turn.choose", Waiting(view));

        BarMessage Say(string key, string detail = "") => new(_localizer.Translate(key), detail, MessageTone.Decision);
    }

    private string AbilityName(GameView view)
    {
        var type = view.Seats.SelectMany(s => s.Pawns).First(p => p.Pawn == _input.Selected).Type;
        return _catalog?.Pawns.FirstOrDefault(p => p.Id == type) is { } pawn ? Translate(pawn.Ability.NameKey) : "";
    }

    /// <summary>Potions that wait say what the chosen pawn gets.</summary>
    private string Waiting(GameView view)
    {
        var waiting = view.Seats.First(s => s.Seat == _viewerSeat).WaitingEffects;
        return waiting.Count == 0 ? ""
            : _localizer.Translate("matchview.turn.choose_waiting", string.Join(", ", waiting.Distinct().Select(effect => _localizer.Translate(EventPlayer.GivenText(effect)))));
    }

    /// <summary>How far the guaranteed 6 is, while the player waits for a pawn to leave the base.</summary>
    private string SureSix(GameView view) => view.Seats.First(s => s.Seat == _viewerSeat).TurnsToSureSix switch
    {
        null => "",
        0 => _localizer.Translate("matchview.turn.sure_six"),
        var turns => _localizer.Translate("matchview.turn.sure_six_in", turns),
    };

    /// <summary>Tall screens get some air around the panels. Short ones give it to the board.</summary>
    private void Arrange()
    {
        var viewport = GetViewportRect().Size;
        var safe = GetGlobalRect();
        var air = Mathf.Clamp((Size.Y - 1920) / 480, 0, 1);
        var isLow = Size.Y < LowScreen;

        // The dark cover hides the whole screen, also behind the camera hole and the gesture bar.
        foreach (var overlay in Overlays)
        {
            overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            (overlay.OffsetLeft, overlay.OffsetTop) = (-safe.Position.X, -safe.Position.Y);
            (overlay.OffsetRight, overlay.OffsetBottom) = (viewport.X - safe.End.X, viewport.Y - safe.End.Y);
        }

        const float content = Spacing.ScreenContent;
        var top = Mathf.Round(Mathf.Lerp(Spacing.Label, 56, air));
        FromTop(_opponents, 0, content, top, OpponentRow.Height);
        var besideOpponents = top + (OpponentRow.Height - HudStyle.MenuButton.Y) / 2;
        top += OpponentRow.Height + Mathf.Round(Mathf.Lerp(Spacing.Small, Spacing.Parts, air));
        FromTop(_round, -Spacing.ScreenEdge, content + 2 * Spacing.ScreenEdge, top, RoundLine.Height);
        // Its middle is the upper line of the messages.
        top += (RoundLine.Height - MessageBar.LineHeight) / 2;
        var messagesHeight = isLow ? MessageBar.LowHeight : MessageBar.Height;
        _messages.IsLow = isLow;
        FromTop(_messages, -Spacing.ScreenEdge, content + 2 * Spacing.ScreenEdge, top, messagesHeight);
        var onMessages = top + (messagesHeight - HudStyle.MenuButton.Y) / 2;
        FromTop(_wholeBoard, 0, HudStyle.MenuButton.X, onMessages, HudStyle.MenuButton.Y);
        FromTop(_openMenu, content - HudStyle.MenuButton.X, HudStyle.MenuButton.X, _opponents.HasRoomForMenu ? besideOpponents : onMessages, HudStyle.MenuButton.Y);
        KeepMessagesClear();

        // The panel goes to the edge of the screen, also under the part that is not safe for buttons.
        var (height, edge) = isLow ? (LowPanelHeight, LowPanelEdge) : (PanelHeight, PanelEdge);
        _controls.SetAnchorsPreset(LayoutPreset.BottomWide);
        (_controls.OffsetLeft, _controls.OffsetRight) = (-safe.Position.X, viewport.X - safe.End.X);
        (_controls.OffsetTop, _controls.OffsetBottom) = (-height, Mathf.Max(0, viewport.Y - safe.End.Y));
        FromBottom(_ownRow, height + BannerRaise + PlayerBanner.OwnHeight, PlayerBanner.OwnHeight);
        foreach (var part in new Control[] { _cards, _card }) FromBottom(part, height - edge, PlayingCard.Height);
        FromBottom(_effects, height - edge, height - edge - Spacing.Small);

        static void FromTop(Control part, float left, float width, float top, float height)
        {
            part.SetAnchorsPreset(LayoutPreset.CenterTop);
            (part.OffsetLeft, part.OffsetRight) = (left - content / 2, left + width - content / 2);
            (part.OffsetTop, part.OffsetBottom) = (top, top + height);
        }

        static void FromBottom(Control part, float top, float height)
        {
            part.SetAnchorsPreset(LayoutPreset.CenterBottom);
            (part.OffsetLeft, part.OffsetRight) = (-content / 2, content / 2);
            (part.OffsetTop, part.OffsetBottom) = (-top, height - top);
        }
    }
}

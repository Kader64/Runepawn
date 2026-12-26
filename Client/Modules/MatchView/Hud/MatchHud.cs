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
    /// <summary>The panels disappear before the last scene.</summary>
    private const float PanelsLeaveSeconds = 0.3f;
    private static readonly Vector2 IconSize = new(64, 64);

    private readonly ILocalizer _localizer;
    private readonly Func<long> _now;
    private readonly TurnInput _input;
    private readonly TurnMessages _texts;

    private readonly OpponentRow _opponents = new();
    private readonly RoundLine _round;
    private readonly MessageBar _messages;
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
    private readonly EndingOverlay _ending = new();
    private readonly Motion _panels = new();
    private readonly ResultOverlay _result = new();
    private readonly TouchButton _openMenu = new() { Name = "OpenMenu", FocusMode = FocusModeEnum.None };
    private readonly MenuWindow _menu;
    private readonly LeaveWindow _leave = new();
    private readonly FinishedWindow _finished;
    private readonly DisconnectedWindow _disconnected;
    private readonly LastPlayerWindow _last = new();
    private readonly HudLayout _layout;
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
    private bool _amongFriends;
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
        _texts = new TurnMessages(localizer, input);
        _round = new RoundLine(localizer);
        _messages = new MessageBar { UpperLine = _round };
        _slot = new TurnSlot(timeline);
        _card = new PawnCard(localizer, Translate);
        _effects = new EffectSheet(localizer);
        _intro = new IntroOverlay(timeline, localizer, isBoardPrepared);
        _menu = new MenuWindow(settings);
        _finished = new FinishedWindow(localizer);
        _disconnected = new DisconnectedWindow(localizer);
        _layout = new HudLayout(this)
        {
            Opponents = _opponents, Round = _round, Messages = _messages, WholeBoard = _wholeBoard, OpenMenu = _openMenu,
            Controls = _controls, OwnRow = _ownRow, Cards = _cards, Card = _card, Effects = _effects, Overlays = Overlays,
        };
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
    /// <summary>The match is over for everybody.</summary>
    public event Action? Ended;
    /// <summary>The player wants to see the result at once.</summary>
    public event Action? EndingSkipped;
    /// <summary>The player wants to leave a match that is still going on.</summary>
    public event Action? LeaveConfirmed;
    /// <summary>Everybody else has left, and the player takes the win now.</summary>
    public event Action? FinishConfirmed;

    public event Action? WholeBoardPressed;
    /// <summary>The viewer's die is thrown. <c>true</c> when the 6 was guaranteed.</summary>
    public event Action<bool>? DieThrown;

    /// <inheritdoc cref="HudLayout.FreeArea"/>
    public (float Top, float Bottom) FreeArea => _layout.FreeArea;

    /// <inheritdoc cref="HudLayout.BoardLift"/>
    public float BoardLift => _layout.BoardLift;

    public OpponentRow Opponents => _opponents;
    public RoundLine Round => _round;
    public CardRow Cards => _cards;
    public PlayerBanner? Own => _own;
    public CommanderButton? Commander => _commander;
    public TurnSlot Slot => _slot;
    public EffectSheet Effects => _effects;
    public PawnCard Card => _card;
    public MessageWindow Message => _message;
    public EndingOverlay Ending => _ending;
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

        Resized += _layout.Arrange;
        _layout.Arrange();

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
        _ending.Skipped += () => EndingSkipped?.Invoke();
        AddChild(_panels);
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
        // The server decides, and its message takes a moment.
        if (!_returnEndsAt.TryGetValue(_viewerSeat, out var ends) || _now() < ends) return;
        _isReturnTimeOver = true;
        // Asks again until the match is over here too.
        _returnEndsAt[_viewerSeat] = _now() + 1000;
        ReturnTimePassed?.Invoke();
    }

    /// <summary>
    /// Any touch during the warning shows that the player is here. The touch still does what it was meant for, e.g. rolls the die.
    /// </summary>
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true } && IsWarningVisible && _offlineSince is null && !_message.IsOpen && !IsOver)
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

    public void ShowSeats(IReadOnlyList<MatchSeat> seats, int viewerSeat, bool amongFriends = false)
    {
        (_seats, _viewerSeat, _amongFriends) = (seats, viewerSeat, amongFriends);
        if (_own?.Player != Info(viewerSeat)) BuildOwn(Info(viewerSeat));
        _opponents.ShowSeats([.. Enumerable.Range(1, seats.Count - 1).Select(turn => (viewerSeat + turn) % seats.Count).Select(seat => (seat, Info(seat)))]);
        // The place of the menu button depends on the number of opponents.
        _layout.Arrange();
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

    public void UncoverBoard() => _intro.Uncover();

    public void ShowActiveSeat(int seat)
    {
        var isNew = _activeSeat is not null && _activeSeat != seat;
        SetActiveSeat(seat);
        if (isNew && seat != _viewerSeat) Announce("matchview.turn.opponent", Info(seat).Name);
        ShowSlot();
        if (!isNew || seat != _viewerSeat) return;
        _own?.Pulse();
        _slot.Pulse();
        UiSound.Play(this, SoundNames.TurnStart);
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
        _round.Show(RoundInfo.Of(round, view.LastRound));
        if (round != view.LastRound) return false;
        Announce("matchview.event.last_round");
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

    public bool ShowFinished(int seat, int place)
    {
        // The last place is the end of the match, and the result says it. The viewer gets a window.
        if (place >= _seats.Count - 1) return false;
        if (seat != _viewerSeat) Announce("matchview.event.finished", Info(seat).Name);
        return true;
    }

    /// <summary>The scene at the end or the result is there.</summary>
    private bool IsOver => _ending.Visible || _result.Visible;

    public void ShowTimeUp()
    {
        ClearBoard();
        _ending.ShowTimeUp();
    }

    public void ShowEnding(MatchEnding ending)
    {
        ClearBoard();
        _ending.ShowEnding(ending);
    }

    /// <summary>Takes away everything that lies over the board, because nobody plays any more.</summary>
    private void ClearBoard()
    {
        if (_ending.Visible) return;
        CloseWindows();
        _disconnected.Close();
        Ended?.Invoke();
        var parts = new Control[] { _messages, _opponents, _round, _wholeBoard, _openMenu, _controls, _ownRow, _cards, _card, _effects };
        _panels.Play(PanelsLeaveSeconds, t =>
        {
            foreach (var part in parts) Motion.Fade(part, 1 - t);
        });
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
        if (!IsLastPlayer || _playsOn || _last.IsOpen || _absence is not null || _message.IsOpen || IsOver) return;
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
        var isOver = _message.IsOpen || IsOver;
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
        _layout.KeepMessagesClear();
    }

    public void ShowProblem(MatchProblem? problem, ErrorCode? error = null)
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
        }
    }

    public void ShowResult(IReadOnlyList<int> places, MatchEndReason reason)
    {
        CloseWindows();
        if (!_ending.Visible) Ended?.Invoke();
        if (places.Count == 0 || _view is null)
        {
            _message.Open("matchview.result.aborted", _localizer.Translate("matchview.result.aborted_text"));
            return;
        }

        var summary = ResultSummary.Of(_localizer, _view, places, reason, _botPlaysForViewer, seat => Info(seat).Name);
        _result.Open(
            summary.Look, summary.TitleKey, summary.Text,
            _view.Seats.First(s => s.Seat == summary.PodiumSeat).Pawns.Select(p => p.Type),
            Info(summary.PodiumSeat).Style.Color,
            [.. summary.Rows.Select(row => new ResultPlayer(Info(row.Seat), row.Homes, row.Place, row.Note))],
            withSound: !_ending.Visible);
    }

    /// <summary>Closes the window that is open, or opens the menu. A place waits for the player's choice.</summary>
    public void PressBack()
    {
        if (_ending.Visible && !_result.Visible)
        {
            EndingSkipped?.Invoke();
            return;
        }
        if (_finished.IsOpen || _disconnected.IsOpen || _last.IsOpen) return;
        if (_leave.IsOpen || _menu.IsOpen) CloseWindows();
        else if (!_intro.IsPlaying && !_message.IsOpen && !_result.Visible) _menu.Open();
    }

    /// <summary>They cover the whole screen, the later ones on top.</summary>
    private Control[] Overlays => [_intro, _ending, _result];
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
            penalty: !_amongFriends && others.Any(s => !s.IsBot));
    }

    /// <summary>Opens once, when the player gets a place and at least two others still play.</summary>
    private void ShowFinished(GameView view)
    {
        var place = MatchEnding.PlaceOf(view.FinishedSeats, _viewerSeat);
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

    private string Translate(string key) => CatalogTexts.Readable(key, _localizer.Translate(key));

    private PawnDefinition? DefinitionOf(PawnTypeId pawn) => _catalog?.Pawns.FirstOrDefault(definition => definition.Id == pawn);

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
        _cards.Update(seat, _input, SetOf, type => DefinitionOf(type)?.Ability.Kind);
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
            _card.Update(pawn, SetOf(pawn.Type), DefinitionOf(pawn.Type), _input);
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
        var isOver = _message.IsOpen || IsOver || _disconnected.IsOpen;
        _messages.Show(isOver ? null : _texts.Problem(_offlineSince is not null, _warningEndsAt, _now()) ?? _news ?? _texts.Decision(_view, _catalog));
    }
}

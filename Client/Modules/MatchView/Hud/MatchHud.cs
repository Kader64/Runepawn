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
    private const int ControlsHeight = 780;
    /// <summary>Height that the board needs to be as wide as the screen of a phone.</summary>
    private const int SmallestBoard = 754;

    private readonly ILocalizer _localizer;
    private readonly PortraitStudio _portraits;
    private readonly Func<long> _now;
    private readonly TurnInput _input;

    private readonly OpponentRow _opponents;
    private readonly RoundPlate _round;
    private readonly PanelContainer _controls = new() { ThemeTypeVariation = ThemeVariations.ControlsPanel };
    private readonly VBoxContainer _content = HudStyle.Spaced(new VBoxContainer(), Spacing.Parts);
    /// <summary>Keeps the buttons above the part of the screen that is not safe for them.</summary>
    private readonly Control _unsafe = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly HomeRow _homes = new();
    private readonly WaitingEffects _waiting = new(68);
    private readonly TurnTimer _timer = new(TextSize.Heading);
    private readonly VBoxContainer _turn = HudStyle.Spaced(new VBoxContainer(), Spacing.Parts);
    private readonly CardRow _cards;
    private readonly TurnPanel _turnPanel = new();
    private readonly PawnCard _card;
    private readonly Button _wholeBoard = new() { FocusMode = FocusModeEnum.None, Visible = false };
    private readonly IntroOverlay _intro;
    private readonly MessageWindow _message = new();
    private readonly ResultOverlay _result = new();
    private readonly Button _openMenu = new() { Name = "OpenMenu", FocusMode = FocusModeEnum.None };
    private readonly MenuWindow _menu;
    private readonly LeaveWindow _leave = new();
    private readonly FinishedWindow _finished;
    private readonly DisconnectedWindow _disconnected = new();
    /// <summary>The player has already decided to watch the others.</summary>
    private bool _finishedShown;

    private readonly PanelContainer _warning = new() { ThemeTypeVariation = ThemeVariations.PlaquePanel, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _warningText = HudStyle.Text(TextSize.Note, HorizontalAlignment.Center);
    private readonly ConnectionBar _offline = new();
    private long? _offlineSince;
    private readonly Label _announcement = HudStyle.Outlined(HudStyle.Text(TextSize.Heading, HorizontalAlignment.Center), 22);
    private Tween? _announcementFade;

    private GameView? _view;
    private CatalogResponse? _catalog;
    private IReadOnlyList<MatchSeat> _seats = [];
    private int _viewerSeat;
    private long _turnEndsAt;
    private long? _warningEndsAt;
    private bool _botPlaysForViewer;
    /// <summary>Why the window about the disconnection is open.</summary>
    private AbsenceReason? _absence;

    private enum AbsenceReason { Offline, Bot }

    /// <param name="isBoardPrepared">The players slide in only then.</param>
    public MatchHud(ILocalizer localizer, Timeline timeline, PortraitStudio portraits, TurnInput input, ISettingsStore? settings, Func<long> now, Func<bool> isBoardPrepared)
    {
        (_localizer, _portraits, _input, _now) = (localizer, portraits, input, now);
        _opponents = new OpponentRow(localizer);
        _round = new RoundPlate(localizer);
        _cards = new CardRow(portraits, localizer);
        _card = new PawnCard(portraits, localizer, Translate);
        _intro = new IntroOverlay(timeline, localizer, isBoardPrepared);
        _menu = new MenuWindow(settings);
        _finished = new FinishedWindow(localizer);
    }

    public event Action<GameAction>? ActionChosen;
    /// <summary>The selection changed, so the marks on the board must change too.</summary>
    public event Action? SelectionChanged;
    public event Action? PresenceConfirmed;
    public event Action? RetryPressed;
    /// <summary>The match is over for the player, who goes back to the menu.</summary>
    public event Action? Left;
    /// <summary>The player wants to leave a match that is still going on.</summary>
    public event Action? LeaveConfirmed;

    public event Action? WholeBoardPressed;

    /// <summary>The part of the screen that is free for the board, in viewport pixels.</summary>
    public (float Top, float Bottom) FreeArea
    {
        get
        {
            var (opponents, bottom) = (_opponents.GetGlobalRect().End.Y + Spacing.Small, _controls.GetGlobalRect().Position.Y - 2);
            // On the shortest screens the board keeps its size, and the plate lies on its wall.
            return (Mathf.Max(opponents, Mathf.Min(opponents + RoundPlate.Height + Spacing.Small, bottom - SmallestBoard)), bottom);
        }
    }

    public OpponentRow Opponents => _opponents;
    public RoundPlate Round => _round;
    public CardRow Cards => _cards;
    public WaitingEffects Waiting => _waiting;
    public PawnCard Card => _card;
    public MessageWindow Message => _message;
    public ResultOverlay Result => _result;
    public Button OpenMenu => _openMenu;
    public MenuWindow Menu => _menu;
    public LeaveWindow Leave => _leave;
    public FinishedWindow Finished => _finished;
    public Button Primary => _turnPanel.Button;
    public Button WholeBoard => _wholeBoard;
    public string AnnouncementText => _announcement.Text;
    public DisconnectedWindow Disconnected => _disconnected;
    public ConnectionBar Offline => _offline;
    public bool IsWarningVisible => _warning.Visible;

    // Before any button is inside the tree, so the ones added later are heard too.
    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        AddChild(_opponents);
        AddChild(_round);
        AddChild(_controls);
        var column = HudStyle.Spaced(new VBoxContainer(), 0);
        _controls.AddChild(column);
        column.AddChild(_content);
        column.AddChild(_unsafe);
        _content.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _content.CustomMinimumSize = new Vector2(Spacing.ScreenContent, 0);

        var status = HudStyle.Spaced(new HBoxContainer(), Spacing.Parts);
        status.CustomMinimumSize = new Vector2(0, 80);
        _timer.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        status.AddChild(_homes);
        status.AddChild(_waiting);
        status.AddChild(_timer);
        _content.AddChild(status);

        // The pawn's card takes the place of the rest, so the board never moves.
        _turn.AddChild(_cards);
        _turn.AddChild(_turnPanel);
        _content.AddChild(_turn);
        _content.AddChild(_card);

        AddChild(_announcement);
        AddChild(_wholeBoard);
        var icon = Look.Picture(Look.Ui(UiNames.IconWholeBoard), default);
        _wholeBoard.AddChild(icon);
        icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (icon.OffsetLeft, icon.OffsetTop, icon.OffsetRight, icon.OffsetBottom) = (40, 34, -40, -48);

        AddChild(_openMenu);
        var lines = Look.Picture(Look.Ui(UiNames.IconMenu), default);
        _openMenu.AddChild(lines);
        (lines.Position, lines.Size) = (new Vector2(35, 30), new Vector2(90, 90));

        BuildWarning();
        AddChild(_offline);
        foreach (var overlay in Overlays) AddChild(overlay);
        foreach (var window in Windows)
        {
            // This control already keeps clear of the camera hole and the system bars.
            window.SafeArea = _ => GetGlobalRect();
            AddChild(window);
        }

        Resized += Arrange;
        Arrange();

        Primary.Pressed += () => Choose(_input.Roll ?? _input.EndTurn);
        _cards.PawnPressed += pawn => Choose(_input.TapPawn(pawn));
        _cards.CommanderPressed += () => Choose(_input.PressCommander());
        _wholeBoard.Pressed += () => WholeBoardPressed?.Invoke();
        _card.UsePressed += UseSelected;
        _card.MovePressed += () => Choose(_input.SelectedMove);
        _card.CurePressed += () => Choose(_input.SelectedCure);
        _card.ClosePressed += () => { _input.ClearSelection(); Refresh(); };
        _openMenu.Pressed += _menu.Open;
        _menu.LeavePressed += AskToLeave;
        _leave.LeaveConfirmed += () => LeaveConfirmed?.Invoke();
        _finished.LeavePressed += () => LeaveConfirmed?.Invoke();
        _disconnected.ReturnPressed += () => PresenceConfirmed?.Invoke();
        _message.Left += () => Left?.Invoke();
        _message.RetryPressed += () => RetryPressed?.Invoke();
        _result.Left += () => Left?.Invoke();
        Refresh();
    }

    public override void _Process(double delta)
    {
        var left = _turnEndsAt - _now();
        _timer.ShowTime(left);
        _opponents.ShowTime(left);
        ShowAbsence();
        if (_warningEndsAt is { } endsAt)
            _warningText.Text = _localizer.Translate("matchview.warning.countdown", Math.Max(0, (endsAt - _now() + 999) / 1000));
    }

    /// <summary>
    /// Any touch during the warning shows that the player is here. The touch still does what it was meant for, e.g. rolls the die.
    /// </summary>
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true } && _warning.Visible && _offlineSince is null && !_message.Visible && !_result.Visible)
            PresenceConfirmed?.Invoke();
    }

    /// <summary>Sends the action, or only redraws when the tap changed the selection.</summary>
    public void Choose(GameAction? action)
    {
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
        _opponents.ShowSeats([.. Enumerable.Range(1, seats.Count - 1).Select(turn => (viewerSeat + turn) % seats.Count).Select(seat => (seat, Info(seat)))]);
        foreach (var seat in seats)
        {
            ShowController(seat.Seat, seat.Controller);
        }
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
        // Hidden without changing the size of the row.
        _timer.Modulate = seat == _viewerSeat ? Colors.White : Colors.Transparent;
        _opponents.ShowActiveSeat(seat);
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
        Announce(news, AnnouncementTone.Good);
        return true;
    }

    public void ShowState(GameView view, IReadOnlyList<LegalAction> legalActions, long turnEndsAt)
    {
        (_view, _turnEndsAt) = (view, turnEndsAt);
        _input.Update(view, legalActions);
        _round.Show(RoundInfo.Of(view));
        foreach (var seat in view.Seats)
        {
            var homes = seat.Pawns.Count(p => p.Location.Zone == PawnZone.Home);
            if (seat.Seat == view.ViewerSeat)
            {
                _homes.Show(homes);
                _waiting.Show(seat.WaitingEffects);
                continue;
            }
            _opponents.ShowHomes(seat.Seat, homes);
            _opponents.ShowWaiting(seat.Seat, seat.WaitingEffects);
        }
        ShowFinished(view);
        Refresh();
    }

    public void Announce(string key, AnnouncementTone tone, params object[] args) =>
        ShowAnnouncement(args.Length == 0 ? Translate(key) : _localizer.Translate(key, args), tone);

    public void ShowFinished(int seat)
    {
        // A duel ends at once, and the result says it. The viewer gets a window.
        if (_seats.Count <= Board.MinPlayers || seat == _viewerSeat) return;
        Announce("matchview.event.finished", AnnouncementTone.Bad, Info(seat).Name);
    }

    public void ShowError(ErrorCode error) => Announce("error." + error, AnnouncementTone.Bad);

    public void ShowInactivityWarning(long? endsAt)
    {
        _warningEndsAt = endsAt;
        _warning.Visible = endsAt is not null;
    }

    public void ShowController(int seat, SeatController controller)
    {
        if (seat != _viewerSeat)
        {
            _opponents.ShowBot(seat, controller == SeatController.Bot && !_seats.First(s => s.Seat == seat).IsBot);
            return;
        }
        _botPlaysForViewer = controller == SeatController.Bot;
        ShowAbsence();
    }

    public void ShowOnline(bool online)
    {
        _offlineSince = online ? null : _offlineSince ?? _now();
        ShowAbsence();
    }

    /// <summary>The bar at once, and the window after a longer break or when the bot plays. A result and a problem have their own windows.</summary>
    private void ShowAbsence()
    {
        var isOver = _message.Visible || _result.Visible;
        // Nothing more can happen to a player who already has a place.
        var isPlaying = _seats.Count > 0 && _view?.FinishedSeats.Contains(_viewerSeat) != true;
        var isOffline = _offlineSince is not null;
        var isLong = _now() - _offlineSince >= MatchTuning.OfflineWindowMs;
        AbsenceReason? reason = isOver || !isPlaying ? null
            : isLong ? AbsenceReason.Offline
            : _botPlaysForViewer ? AbsenceReason.Bot : null;

        _offline.Visible = isOffline && !isOver && reason != AbsenceReason.Offline;
        if (reason == _absence) return;
        _absence = reason;
        if (reason is null)
        {
            _disconnected.Close();
            return;
        }
        CloseWindows();
        _disconnected.Open(isOffline: reason == AbsenceReason.Offline);
    }

    /// <summary>The way back is there only while the board is enlarged.</summary>
    public void ShowZoomed(bool zoomed) => _wholeBoard.Visible = zoomed;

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
            case MatchProblem.EndedWhileAway:
                CloseWindows();
                _message.Open("matchview.problem.ended", _localizer.Translate("matchview.problem.ended_text"));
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
        if (_finished.Visible || _disconnected.Visible) return;
        if (_leave.Visible || _menu.Visible) CloseWindows();
        else if (!_intro.Visible && !_message.Visible && !_result.Visible) _menu.Open();
    }

    /// <summary>They cover the whole screen, the later ones on top.</summary>
    private Control[] Overlays => [_intro, _result];
    /// <summary>Above the overlays.</summary>
    private SheetWindow[] Windows => [_finished, _menu, _leave, _disconnected, _message];

    private void CloseWindows()
    {
        foreach (var window in new SheetWindow[] { _finished, _menu, _leave }) window.Close();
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

    private void Refresh()
    {
        SelectionChanged?.Invoke();
        _card.Visible = false;
        _turn.Visible = true;
        if (_view is null) return;

        var seat = _view.Seats.First(s => s.Seat == _viewerSeat);
        _cards.Update(_view, _input, _catalog?.Commanders.FirstOrDefault(c => c.Id == seat.Commander)?.Uses);
        ShowTurn(_view);
        if (_input.Selected is not { } selected) return;

        var pawn = _view.Seats.SelectMany(s => s.Pawns).First(p => p.Pawn == selected);
        _card.Update(pawn, Palette.Player(selected.Seat, _viewerSeat, _view.Seats.Count), _catalog?.Pawns.FirstOrDefault(p => p.Id == pawn.Type), _input);
        _card.Visible = true;
        _turn.Visible = false;
    }

    private void ShowTurn(GameView view)
    {
        var rolled = view.Roll is { } roll ? _localizer.Translate(RoundInfo.Of(view).IsDouble ? "matchview.turn.rolled_double" : "matchview.turn.rolled", roll) : "";
        var die = view.Roll is { } value ? _portraits.Die(value) : null;

        if (view.FinishedSeats.Contains(_viewerSeat) && view.Phase != TurnPhase.Finished)
            _turnPanel.ShowInfo(null, _localizer.Translate("matchview.event.finished_own"), _localizer.Translate("matchview.turn.finished"));
        else if (view.ActiveSeat != _viewerSeat)
            _turnPanel.ShowInfo(null, _localizer.Translate("matchview.turn.opponent"));
        else if (_input.IsOrdering)
            _turnPanel.ShowInfo(null, Translate(CatalogTexts.CommanderName(view.Seats.First(s => s.Seat == _viewerSeat).Commander)),
                _localizer.Translate(_input.Ordered is null ? "matchview.turn.order_pawn" : "matchview.hint.target"));
        else if (_input.Roll is not null)
            _turnPanel.ShowAction(Look.Ui(UiNames.IconBattle), _localizer.Translate("matchview.action.roll"), SureSix(view));
        else if (_input.EndTurn is not null)
            _turnPanel.ShowAction(null, _localizer.Translate("matchview.action.end_turn"), view.Phase == TurnPhase.ChooseMove
                ? _localizer.Translate("matchview.turn.no_move", view.Roll ?? 0)
                : _localizer.Translate("matchview.turn.after_move"));
        else if (rolled != "")
            _turnPanel.ShowInfo(die, rolled, _input.OnlyMove is not null ? _localizer.Translate("matchview.turn.only_move") : _input.LegalActions.Count > 0 ? ChooseText(view) : "");
        else
            _turnPanel.ShowInfo(null, _localizer.Translate("matchview.turn.own"));
    }

    /// <summary>Potions that wait say what the chosen pawn gets.</summary>
    private string ChooseText(GameView view)
    {
        var waiting = view.Seats.First(s => s.Seat == _viewerSeat).WaitingEffects;
        return waiting.Count == 0
            ? _localizer.Translate("matchview.turn.choose")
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
        var extra = Mathf.Floor(110 * air);

        // The dark cover hides the whole screen, also behind the camera hole and the gesture bar.
        foreach (var overlay in Overlays)
        {
            overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            (overlay.OffsetLeft, overlay.OffsetTop) = (-safe.Position.X, -safe.Position.Y);
            (overlay.OffsetRight, overlay.OffsetBottom) = (viewport.X - safe.End.X, viewport.Y - safe.End.Y);
        }

        var top = Mathf.Lerp(16, 60, air);
        const float half = Spacing.ScreenContent / 2f;
        foreach (var part in new Control[] { _opponents, _openMenu })
        {
            part.SetAnchorsPreset(LayoutPreset.CenterTop);
            (part.OffsetTop, part.OffsetBottom) = (top, top + OpponentRow.Height);
        }
        (_opponents.OffsetLeft, _opponents.OffsetRight) = (-half, -half + HudStyle.OpponentWidth);
        (_openMenu.OffsetLeft, _openMenu.OffsetRight) = (half - HudStyle.MenuButtonSize, half);

        // The panel goes to the edge of the screen, also under the part that is not safe for buttons.
        var below = Mathf.Max(0, viewport.Y - safe.End.Y);
        _unsafe.CustomMinimumSize = new Vector2(0, below);
        _controls.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        _controls.GrowVertical = GrowDirection.Begin;
        _controls.OffsetBottom = below;
        _controls.OffsetTop = below - (ControlsHeight + extra + below);
        _card.SetExtraHeight(extra);
        _offline.PlaceAbove(ControlsHeight + extra);

        _round.SetAnchorsPreset(LayoutPreset.CenterTop);
        _round.GrowHorizontal = GrowDirection.Both;
        (_round.OffsetTop, _round.OffsetBottom) = (top + OpponentRow.Height + Spacing.Small, top + OpponentRow.Height + Spacing.Small + RoundPlate.Height);

        var free = _round.OffsetBottom;
        _warning.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        _warning.GrowHorizontal = GrowDirection.Both;
        (_warning.OffsetTop, _warning.OffsetBottom) = (free + 12, free + 192);
        _announcement.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (_announcement.OffsetTop, _announcement.OffsetBottom) = (free + 10, free + 110);

        _wholeBoard.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        var edge = _controls.OffsetTop - 20;
        (_wholeBoard.OffsetLeft, _wholeBoard.OffsetRight, _wholeBoard.OffsetTop, _wholeBoard.OffsetBottom) = (-184, -34, edge - 150, edge);
    }

    private void ShowAnnouncement(string text, AnnouncementTone tone)
    {
        _announcement.Text = text;
        _announcement.AddThemeColorOverride("font_color", tone switch
        {
            AnnouncementTone.Good => Palette.Gold,
            AnnouncementTone.Bad => UiColors.Coral,
            _ => UiColors.Cream,
        });
        _announcement.Modulate = Colors.White;
        _announcementFade?.Kill();
        _announcementFade = CreateTween();
        _announcementFade.TweenInterval(MatchTuning.AnnouncementSeconds);
        _announcementFade.TweenProperty(_announcement, "modulate:a", 0, 0.3);
    }

    private void BuildWarning()
    {
        AddChild(_warning);
        _warning.CustomMinimumSize = new Vector2(Spacing.ScreenContent, 180);
        _warningText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _warning.AddChild(_warningText);
    }
}

using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>All panels over the board. Reports what the player pressed and shows what the session tells it.</summary>
internal sealed partial class MatchHud : Control, IMatchHud
{
    private const int SideMargin = 24;
    private const int ControlsHeight = 470;

    private readonly ILocalizer _localizer;
    private readonly PortraitStudio _portraits;
    private readonly Func<long> _now;
    private readonly TurnInput _input;

    private readonly PlayerBanner _enemyBanner;
    private readonly PlayerBanner _ownBanner;
    private readonly AbilityBar _abilities;
    private readonly PawnCard _card;
    private readonly IntroOverlay _intro;
    private readonly MessageOverlay _message = new();

    private readonly VBoxContainer _bottom = HudStyle.Spaced(new VBoxContainer(), 12);
    private readonly VBoxContainer _controls = HudStyle.Spaced(new VBoxContainer(), 12);
    private readonly Label _hint = HudStyle.Text(42, HorizontalAlignment.Center);
    private readonly Button _primary = new() { ThemeTypeVariation = "PrimaryButton", SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None };
    private readonly HBoxContainer _pawnRow = HudStyle.Spaced(new HBoxContainer(), 14);
    private PortraitButton? _reroll;

    private readonly PanelContainer _warning = new() { Visible = false };
    private readonly Label _warningText = HudStyle.Text(42);
    private readonly PanelContainer _offline = new() { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _announcement = HudStyle.Text(64, HorizontalAlignment.Center);
    private Tween? _announcementFade;

    private GameView? _view;
    private CatalogResponse? _catalog;
    private int _viewerSeat;
    private long _turnEndsAt;
    private long? _warningEndsAt;
    private bool _botPlaysForViewer;

    public MatchHud(ILocalizer localizer, Timeline timeline, PortraitStudio portraits, TurnInput input, Func<long> now)
    {
        (_localizer, _portraits, _input, _now) = (localizer, portraits, input, now);
        _enemyBanner = new PlayerBanner(own: false, localizer);
        _ownBanner = new PlayerBanner(own: true, localizer);
        _abilities = new AbilityBar(portraits, Translate);
        _card = new PawnCard(portraits, localizer, Translate);
        _intro = new IntroOverlay(timeline, localizer);
    }

    public event Action<GameAction>? ActionChosen;
    /// <summary>The selection changed, so the marks on the board must change too.</summary>
    public event Action? SelectionChanged;
    public event Action? PresenceConfirmed;
    public event Action? RetryPressed;
    public event Action? Left;

    /// <summary>The part of the screen that is free for the board, in viewport pixels.</summary>
    public (float Top, float Bottom) FreeArea => (_enemyBanner.GetGlobalRect().End.Y + 10, _bottom.GetGlobalRect().Position.Y - 4);

    public AbilityBar Abilities => _abilities;
    public PawnCard Card => _card;
    public MessageOverlay Message => _message;
    public Button Primary => _primary;
    public Button? RerollButton => _reroll;
    public string AnnouncementText => _announcement.Text;
    public bool IsWarningVisible => _warning.Visible;

    // Before any button is inside the tree, so the ones added later are heard too.
    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        AddChild(_enemyBanner);
        _enemyBanner.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (_enemyBanner.OffsetLeft, _enemyBanner.OffsetTop, _enemyBanner.OffsetRight) = (SideMargin, 16, -SideMargin);

        AddChild(_bottom);
        _bottom.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (_bottom.OffsetLeft, _bottom.OffsetRight, _bottom.OffsetBottom) = (SideMargin, -SideMargin, -16);
        _bottom.GrowVertical = GrowDirection.Begin;

        // The card takes the place of the controls, so the board never moves.
        var switcher = new Control { CustomMinimumSize = new Vector2(0, ControlsHeight), MouseFilter = MouseFilterEnum.Ignore };
        _bottom.AddChild(switcher);
        foreach (var panel in new Control[] { _controls, _card })
        {
            switcher.AddChild(panel);
            panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        _bottom.AddChild(_ownBanner);

        _controls.Alignment = BoxContainer.AlignmentMode.End;
        _hint.CustomMinimumSize = new Vector2(0, 60);
        _hint.AddThemeConstantOverride("outline_size", 14);
        _hint.AddThemeColorOverride("font_outline_color", Palette.Night);
        _controls.AddChild(_hint);
        var buttons = HudStyle.Spaced(new HBoxContainer(), 14);
        buttons.CustomMinimumSize = new Vector2(0, 140);
        buttons.AddChild(_primary);
        _controls.AddChild(buttons);
        _abilities.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _abilities.SizeFlagsStretchRatio = Board.PawnsPerPlayer;
        _pawnRow.AddChild(_abilities);
        _controls.AddChild(_pawnRow);

        AddChild(_announcement);
        _announcement.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (_announcement.OffsetTop, _announcement.OffsetBottom) = (170, 270);
        _announcement.AddThemeConstantOverride("outline_size", 22);
        _announcement.AddThemeColorOverride("font_outline_color", Palette.Night);

        BuildWarning();
        BuildOffline();
        foreach (var overlay in new Control[] { _intro, _message })
        {
            AddChild(overlay);
            overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        _primary.Pressed += () => Choose(_input.Roll ?? _input.EndTurn);
        _abilities.Pressed += pawn => { _input.Select(pawn); Refresh(); };
        _card.UsePressed += UseSelected;
        _card.MovePressed += () => Choose(_input.SelectedMove);
        _card.CurePressed += () => Choose(_input.SelectedCure);
        _card.ClosePressed += () => { _input.ClearSelection(); Refresh(); };
        _message.Left += () => Left?.Invoke();
        Refresh();
    }

    public override void _Process(double delta)
    {
        foreach (var banner in new[] { _ownBanner, _enemyBanner }) banner.ShowTime(_turnEndsAt - _now(), MatchTuning.FullTurnMs);
        if (_warningEndsAt is { } endsAt)
            _warningText.Text = _localizer.Translate("matchview.warning.countdown", Math.Max(0, (endsAt - _now() + 999) / 1000));
    }

    /// <summary>
    /// Any touch shows that the player is back. The touch still does what it was meant for, e.g. rolls the die.
    /// </summary>
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true } && _warning.Visible && !_offline.Visible && !_message.Visible)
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
        _viewerSeat = viewerSeat;
        foreach (var seat in seats)
        {
            Banner(seat.Seat).ShowName(seat.Player.DisplayName);
            ShowController(seat.Seat, seat.Controller);
        }
    }

    public void ShowCatalog(CatalogResponse catalog)
    {
        _catalog = catalog;
        Refresh();
    }

    public Task ShowIntroAsync(int startingSeat, CancellationToken cancellation) =>
        _intro.PlayAsync(_ownBanner.PlayerName, _enemyBanner.PlayerName, startingSeat == _viewerSeat, cancellation);

    public void ShowActiveSeat(int seat)
    {
        _ownBanner.SetActive(seat == _viewerSeat);
        _enemyBanner.SetActive(seat != _viewerSeat);
    }

    public void ShowState(GameView view, IReadOnlyList<LegalAction> legalActions, long turnEndsAt)
    {
        (_view, _turnEndsAt) = (view, turnEndsAt);
        _input.Update(view, legalActions);
        foreach (var seat in view.Seats)
            Banner(seat.Seat).ShowHomes(seat.Pawns.Count(p => p.Location.Zone == PawnZone.Home));
        Refresh();
    }

    public void Announce(string key, AnnouncementTone tone, params object[] args) =>
        ShowAnnouncement(args.Length == 0 ? Translate(key) : _localizer.Translate(key, args), tone);

    public void ShowError(ErrorCode error) => Announce("error." + error, AnnouncementTone.Bad);

    public void ShowInactivityWarning(long? endsAt)
    {
        _warningEndsAt = endsAt;
        RefreshWarning();
    }

    public void ShowController(int seat, SeatController controller)
    {
        Banner(seat).ShowBot(controller == SeatController.Bot);
        if (seat != _viewerSeat) return;
        _botPlaysForViewer = controller == SeatController.Bot;
        RefreshWarning();
    }

    public void ShowOnline(bool online) => _offline.Visible = !online;

    public void ShowProblem(MatchProblem? problem, ErrorCode? error = null)
    {
        var detail = error is null ? "" : _localizer.Translate("error." + error);
        switch (problem)
        {
            case null:
                _message.Visible = false;
                break;
            case MatchProblem.LoadFailed:
                _message.Open("matchview.problem.load", detail, Palette.Cream, "matchview.problem.retry", () => RetryPressed?.Invoke());
                break;
            case MatchProblem.EndedWhileAway:
                _message.Open("matchview.problem.ended", _localizer.Translate("matchview.problem.ended_text"), Palette.Cream);
                break;
        }
    }

    public void ShowResult(int? winnerSeat, MatchEndReason reason)
    {
        if (winnerSeat is null)
            _message.Open("matchview.result.aborted", _localizer.Translate("matchview.result.aborted_text"), Palette.Cream);
        else if (winnerSeat == _viewerSeat)
            _message.Open("matchview.result.won", _localizer.Translate("matchview.result.won_text"), Palette.Gold);
        else
            _message.Open("matchview.result.lost", _localizer.Translate("matchview.result.lost_text", _enemyBanner.PlayerName), Palette.Cream);
    }

    private PlayerBanner Banner(int seat) => seat == _viewerSeat ? _ownBanner : _enemyBanner;

    private string Translate(string key) => CatalogTexts.Readable(key, _localizer.Translate(key));

    private void Refresh()
    {
        SelectionChanged?.Invoke();
        _primary.Text = _input.Roll is null && _input.EndTurn is not null ? "matchview.action.end_turn" : "matchview.action.roll";
        _primary.Disabled = _input.Roll is null && _input.EndTurn is null;
        _card.Visible = false;
        _controls.Visible = true;
        if (_view is null) return;

        _hint.Text = Hint(_view);
        _abilities.Update(_view, _input);
        RefreshReroll(_view.Seats.First(s => s.Seat == _viewerSeat));
        if (_input.Selected is not { } selected) return;

        var pawn = _view.Seats.SelectMany(s => s.Pawns).First(p => p.Pawn == selected);
        _card.Update(pawn, selected.Seat == _viewerSeat, _catalog?.Pawns.FirstOrDefault(p => p.Id == pawn.Type), _input);
        _card.Visible = true;
        _controls.Visible = false;
    }

    /// <summary>The commander stands next to the pawns. Its ability repeats a roll.</summary>
    private void RefreshReroll(SeatState seat)
    {
        if (_reroll is null)
        {
            _reroll = new PortraitButton(_portraits.Commander(seat.Commander, own: true), _localizer.Translate("matchview.action.reroll"));
            _reroll.Pressed += () => Choose(_input.Reroll);
            _pawnRow.AddChild(_reroll);
        }

        var usable = _input.Reroll is not null;
        _reroll.Disabled = !usable;
        _reroll.Show(usable, isDim: !usable, seat.CommanderUsesLeft);
    }

    private string Hint(GameView view)
    {
        if (view.ActiveSeat != _viewerSeat) return _localizer.Translate("matchview.hint.opponent");
        if (_input.LegalActions.Count == 0) return "";
        if (_input.Roll is not null) return _localizer.Translate("matchview.hint.roll");
        if (_input.MovablePawns.Count > 0) return _localizer.Translate("matchview.hint.choose_pawn", view.Roll ?? 0);
        return view.Phase == TurnPhase.ChooseMove
            ? _localizer.Translate("matchview.hint.no_move", view.Roll ?? 0)
            : _localizer.Translate("matchview.hint.after_move");
    }

    private void ShowAnnouncement(string text, AnnouncementTone tone)
    {
        _announcement.Text = text;
        _announcement.AddThemeColorOverride("font_color", tone switch
        {
            AnnouncementTone.Good => Palette.Gold,
            AnnouncementTone.Bad => new Color("ff9a85"),
            _ => Palette.Cream,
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
        _warning.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (_warning.OffsetLeft, _warning.OffsetTop, _warning.OffsetRight) = (SideMargin, 150, -SideMargin);
        _warning.AddThemeStyleboxOverride("panel", HudStyle.Box(new Color("7a2b1a"), margin: 24, border: Palette.Gold, borderWidth: 5));
        _warning.MouseFilter = MouseFilterEnum.Ignore;
        _warningText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _warningText.HorizontalAlignment = HorizontalAlignment.Center;
        _warning.AddChild(_warningText);
    }

    private void RefreshWarning()
    {
        _warning.Visible = _warningEndsAt is not null || _botPlaysForViewer;
        if (_warningEndsAt is null) _warningText.Text = _localizer.Translate("matchview.warning.bot");
    }

    private void BuildOffline()
    {
        AddChild(_offline);
        _offline.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        (_offline.GrowHorizontal, _offline.GrowVertical) = (GrowDirection.Both, GrowDirection.Both);
        _offline.AddThemeStyleboxOverride("panel", HudStyle.Box(Palette.Night with { A = 0.92f }, margin: 40));
        _offline.AddChild(new Label { Text = "matchview.offline" });
    }
}

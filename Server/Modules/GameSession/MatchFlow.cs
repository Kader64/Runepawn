using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.GameSession;

/// <summary>A player who is out of the match for good.</summary>
/// <param name="HasFinished">All their pawns were already home.</param>
/// <param name="AgainstPlayers">As in <c>PlayerLeftMatch</c>.</param>
internal sealed record Leaver(PlayerId Player, bool HasFinished, bool AgainstPlayers);

/// <summary>
/// The course of one match: whose decision it is, how much time is left, and what each player is told.
/// It has no clock, network or threads. <see cref="LiveMatch"/> calls it with the time since the match was created,
/// one call at a time, and then sends <see cref="TakeMessages"/>.
/// </summary>
internal sealed class MatchFlow
{
    private readonly MatchId _match;
    private readonly IGameRules _rules;
    private readonly IBotPlayer _bot;
    private readonly IRandomness _random;
    private readonly MatchTiming _timing;
    private readonly ILogger _logger;

    private readonly Seat[] _seats;
    private readonly List<(PlayerId Player, ServerMessage Message)> _messages = [];
    private readonly List<Leaver> _leavers = [];
    /// <summary>Seats in the order in which their players forfeited.</summary>
    private readonly List<int> _forfeited = [];
    private readonly List<PlayerId> _forfeiters = [];
    /// <summary>
    /// The only player who stayed, when nobody had finished before. They have won, and play on against the bots until they end the
    /// match, stop playing, or finish.
    /// </summary>
    private Seat? _lastPlayer;
    private GameState _state;

    /// <summary>Events of creating the game. They are sent when the first turn starts, <c>null</c> after that.</summary>
    private IReadOnlyList<EmittedEvent>? _openingEvents;

    /// <summary>
    /// The decision the active player was asked for. It stays open when the bot takes over, until the bot makes it.
    /// </summary>
    private ActionPrompt? _prompt;

    private TimeSpan _turnEnds;
    private TimeSpan _botActsAt;

    /// <summary>The active player acted or came back during this turn, so it does not count as inactivity.</summary>
    private bool _activePlayerIsPresent;

    /// <param name="players">In seat order. The bots take the seats after them.</param>
    public MatchFlow(
        MatchId match, GameMode mode, IReadOnlyList<PlayerSummary> players, IReadOnlyList<PlayerSummary> bots, RulesOutcome opening,
        IGameRules rules, IBotPlayer bot, IRandomness random, MatchTiming timing, ILogger logger)
    {
        (_match, Mode, _rules, _bot, _random, _timing, _logger) = (match, mode, rules, bot, random, timing, logger);
        _seats = [.. players.Concat(bots).Select((player, index) => new Seat(index, player, isBot: index >= players.Count))];
        (_state, _openingEvents) = (opening.State, opening.Events);
        SendToAll(new MatchReady(match));
    }

    public MatchId Id => _match;

    public GameMode Mode { get; }

    /// <inheritdoc cref="GameView.Round"/>
    public int Round => _state.Round;

    /// <inheritdoc cref="MatchCompleted.Results"/>
    public IReadOnlyList<PlayerResult> Results => [.. _seats.Where(seat => !seat.IsBot).Select(seat =>
    {
        var loadout = _state.Seats[seat.Index];
        return new PlayerResult(
            seat.Player.Player, loadout.Commander, [.. loadout.Pawns.Select(pawn => pawn.Type)],
            seat.Score.Captured, seat.Score.Lost, seat.Score.Home);
    })];

    /// <summary>In seat order, without the bots.</summary>
    public IReadOnlyList<PlayerId> Players => [.. _seats.Where(seat => !seat.IsBot).Select(seat => seat.Player.Player)];

    /// <summary>Players who get nothing for the match: they left before bringing their pawns home, or the bot was playing for them at the end.</summary>
    public IReadOnlyList<PlayerId> Forfeiters => [.. _forfeiters];

    /// <summary><c>null</c> while the match is running.</summary>
    public MatchEnded? Ending { get; private set; }

    /// <summary>When <see cref="Tick"/> has something to do, <c>null</c> after the end of the match.</summary>
    public TimeSpan? NextTick
    {
        get
        {
            if (Ending is not null) return null;
            if (_openingEvents is not null) return _timing.Join;
            var decision = Active.Controller == SeatController.Bot ? _botActsAt : _turnEnds;
            return _seats.SelectMany(seat => new[] { seat.WarningEnds, seat.ReturnEnds }).Append(decision).Min();
        }
    }

    /// <summary>Everyone who can still join has done it.</summary>
    private bool IsEveryoneHere => _seats.All(seat => seat.IsBot || seat.HasJoined || seat.HasLeft);

    private Seat Active => _seats[_state.ActiveSeat];

    /// <returns>Messages since the last call, in the order to send them.</returns>
    public IReadOnlyList<(PlayerId Player, ServerMessage Message)> TakeMessages()
    {
        var messages = _messages.ToArray();
        _messages.Clear();
        return messages;
    }

    /// <returns>Players who left since the last call, also those who were away when the match ended.</returns>
    public IReadOnlyList<Leaver> TakeLeavers()
    {
        var leavers = _leavers.ToArray();
        _leavers.Clear();
        return leavers;
    }

    public Result Join(PlayerId player, TimeSpan now)
    {
        if (Find(player, out var seat) is { } error) return error;

        seat.HasJoined = true;
        Return(seat, now);
        SendSnapshot(seat, now);
        if (_openingEvents is not null && IsEveryoneHere) StartFirstTurn(now);
        return Result.Ok;
    }

    public Result ConfirmPresence(PlayerId player, TimeSpan now)
    {
        if (Find(player, out var seat) is { } error) return error;

        // The player has no prompt when the bot was making the decisions, so they need the whole state.
        if (Return(seat, now) && seat == Active) SendSnapshot(seat, now);
        return Result.Ok;
    }

    public Result Submit(PlayerId player, long actionNumber, GameAction action, TimeSpan now)
    {
        if (Find(player, out var seat) is { } error) return error;

        if (seat != Active || _prompt?.ActionNumber != actionNumber)
        {
            if (seat.AcceptedActions.Contains(actionNumber)) return Result.Ok;
            if (actionNumber > 0 && actionNumber <= seat.LastActionNumber)
                return Result.Fail(ErrorCode.StaleAction);
            return seat != Active || _openingEvents is not null
                ? Result.Fail(ErrorCode.NotYourTurn)
                : Result.Fail(ErrorCode.InvalidRequest, $"Unknown action number {actionNumber}.");
        }

        var outcome = _rules.Apply(_state, seat.Index, action, RollFor(action), Draw);
        if (!outcome.IsSuccess) return new Result(outcome.Error);

        seat.AcceptedActions.Add(actionNumber);
        Return(seat, now);
        Advance(outcome.Value, now, isAutomatic: false);
        return Result.Ok;
    }

    /// <summary>Lets the player out for good. The bot takes the seat, unless nothing remains to be decided without them.</summary>
    public Result Leave(PlayerId player, TimeSpan now)
    {
        var error = Find(player, out var seat);
        // The player repeats the request when the first reply was lost.
        if (seat is { HasLeft: true }) return Result.Ok;
        if (error is not null) return error;

        if (seat == _lastPlayer)
        {
            // Not a leave: the player takes the win and is told about it.
            End(MatchEndReason.PlayersLeft);
            return Result.Ok;
        }

        Remove(seat, now);
        if (Ending is null && _openingEvents is not null && IsEveryoneHere) StartFirstTurn(now);
        return Result.Ok;
    }

    private void Remove(Seat seat, TimeSpan now)
    {
        seat.HasLeft = true;
        (seat.WarningEnds, seat.ReturnEnds) = (null, null);
        if (!HasFinished(seat)) _forfeited.Add(seat.Index);
        AddLeaver(seat);
        _lastPlayer = FindLastPlayer();
        if (IsDecided())
        {
            End(MatchEndReason.PlayersLeft);
            return;
        }

        // Also when the bot already plays, because the others must know that nobody returns any more.
        HandToBot(seat, now);
    }

    /// <summary>Does what is due: starts the first turn, hands a seat to the bot, takes out a player who did not return, or decides for a player who did not.</summary>
    public void Tick(TimeSpan now)
    {
        if (NextTick is not { } due || now < due) return;

        if (_openingEvents is not null)
        {
            StartFirstTurn(now);
            return;
        }

        if (_lastPlayer?.WarningEnds <= now)
        {
            // Bots would play alone. The win is certain already.
            End(MatchEndReason.PlayersLeft);
            return;
        }

        foreach (var seat in _seats.Where(seat => seat.WarningEnds <= now)) HandToBot(seat, now);
        foreach (var seat in _seats.Where(seat => seat.ReturnEnds <= now))
        {
            Remove(seat, now);
            if (Ending is not null) return;
        }

        if (Active.Controller == SeatController.Bot)
        {
            if (now >= _botActsAt) Advance(ApplyOwn(ChooseForBot()), now, isAutomatic: false);
        }
        else if (now >= _turnEnds)
        {
            // Finishes the turn, unless the player gets an extra roll and new time with it.
            while (Advance(ApplyOwn(ChooseForAbsentPlayer()), now, isAutomatic: true)) { }
        }
    }

    /// <summary>Ends the match without a winner after an error of the server.</summary>
    public void Abort()
    {
        if (Ending is null) End(MatchEndReason.Aborted);
    }

    /// <summary>The match is running and the player has not left it.</summary>
    public bool CanReturn(PlayerId player) => Find(player, out _) is null;

    private Result? Find(PlayerId player, out Seat seat)
    {
        seat = _seats.FirstOrDefault(s => !s.IsBot && s.Player.Player == player)!;
        if (seat is null) return Result.Fail(ErrorCode.NotMatchParticipant);
        return Ending is null && !seat.HasLeft ? null : Result.Fail(ErrorCode.MatchAlreadyEnded);
    }

    /// <summary>All places are known, or nobody is left to play for one.</summary>
    private bool IsDecided() =>
        _state.Phase == TurnPhase.Finished
        || Playing.Count() <= (_lastPlayer is null ? 1 : 0)
        || _seats.All(seat => seat.IsBot || seat.HasLeft);

    /// <summary>Those who have not left and still have pawns to bring home.</summary>
    private IEnumerable<Seat> Playing => _seats.Where(seat => !seat.HasLeft && !HasFinished(seat));

    /// <summary>A player who has finished must not wait for the end any longer, and one who is away cannot choose, so then there is none.</summary>
    private Seat? FindLastPlayer() =>
        _openingEvents is null && !_state.FinishedSeats.Except(_forfeited).Any()
        && Playing.ToArray() is [{ IsBot: false, Controller: SeatController.Player } last] ? last : null;

    private bool HasFinished(Seat seat) => _state.FinishedSeats.Contains(seat.Index);

    /// <summary>The last round has been played and more than one player still had pawns on the way.</summary>
    private bool IsOverByLimit => _state.Phase == TurnPhase.Finished && _state.FinishedSeats.Count < _state.Seats.Count - 1;

    /// <summary>First those who brought their pawns home, then those who stayed, by their pawns when the rules have placed them, then those who forfeited, the first of them last.</summary>
    private IReadOnlyList<int> Places()
    {
        var places = _state.Places.Union(_state.FinishedSeats).Union(_seats.Select(seat => seat.Index)).Except(_forfeited);
        return [.. places, .. _forfeited.AsEnumerable().Reverse()];
    }

    private void AddLeaver(Seat seat)
    {
        _leavers.Add(new Leaver(seat.Player.Player, HasFinished(seat), Players.Count > 1));
        if (!HasFinished(seat)) _forfeiters.Add(seat.Player.Player);
    }

    private void StartFirstTurn(TimeSpan now)
    {
        var events = _openingEvents!;
        _openingEvents = null;
        // Joining does not count as playing.
        _activePlayerIsPresent = false;
        _turnEnds = now + _timing.Intro + _timing.Turn;
        AskForDecision(now);
        _botActsAt += _timing.Intro;
        SendUpdates(events, now);
    }

    /// <summary>The player showed that they are here.</summary>
    /// <returns><c>true</c> when they took control back from the bot.</returns>
    private bool Return(Seat seat, TimeSpan now)
    {
        (seat.WarningEnds, seat.ReturnEnds) = (null, null);
        if (seat == Active) _activePlayerIsPresent = true;
        if (seat.Controller == SeatController.Player) return false;

        seat.Controller = SeatController.Player;
        SendToAll(new SeatControlChanged(_match, seat.Index, seat.Controller));
        if (seat == Active)
        {
            // The bot may have used up most of the turn.
            _turnEnds = now + _timing.Turn;
            if (_prompt is null) AskForDecision(now);
        }
        return true;
    }

    private void HandToBot(Seat seat, TimeSpan now)
    {
        seat.WarningEnds = null;
        if (!seat.HasLeft) seat.ReturnEnds = now + _timing.Return;
        if (seat.Controller == SeatController.Player)
        {
            seat.Controller = SeatController.Bot;
            _botActsAt = now + _timing.BotDecision;
        }
        SendToAll(new SeatControlChanged(_match, seat.Index, seat.Controller, ReturnTimeLeft(seat, now)));
    }

    private GameAction ChooseForBot()
    {
        var legal = _rules.GetLegalActions(_state);
        try
        {
            var action = _bot.ChooseAction(_rules.GetView(_state, _state.ActiveSeat), legal);
            if (legal.Any(option => option.Action == action)) return action;
            _logger.LogError("Match {Match}: the bot chose an illegal action {Action}.", _match, action);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Match {Match}: the bot failed.", _match);
        }
        return ChooseForAbsentPlayer();
    }

    /// <summary>Rolls, moves the most advanced pawn that can move, and ends the turn. Pawns in the base are drawn.</summary>
    private GameAction ChooseForAbsentPlayer()
    {
        var legal = _rules.GetLegalActions(_state).Select(option => option.Action).ToArray();
        if (legal.OfType<RollDice>().FirstOrDefault() is { } roll) return roll;

        var moves = legal.OfType<MovePawn>()
            .GroupBy(move => _state.Seats[move.Pawn.Seat].Pawns.Single(pawn => pawn.Pawn == move.Pawn).Steps ?? -1)
            .MaxBy(group => group.Key)?.ToArray();
        return moves is null ? legal.OfType<EndTurn>().First() : moves[_random.Next(0, moves.Length - 1)];
    }

    /// <summary>Performs an action chosen by the server, which must be legal.</summary>
    private RulesOutcome ApplyOwn(GameAction action)
    {
        var outcome = _rules.Apply(_state, _state.ActiveSeat, action, RollFor(action), Draw);
        return outcome.Value ?? throw new InvalidOperationException($"The rules rejected {action}: {outcome.Error}");
    }

    private int Draw(int options) => _random.Next(0, options - 1);

    private int? RollFor(GameAction action) => action is RollDice or RerollDice ? _random.Next(1, 6) : null;

    /// <summary>Takes over the new state, asks for the next decision and tells the players.</summary>
    /// <param name="isAutomatic">The server is playing the turn of a player whose time ran out.</param>
    /// <returns><c>true</c> when the server must also make the next decision.</returns>
    private bool Advance(RulesOutcome outcome, TimeSpan now, bool isAutomatic)
    {
        var previous = Active;
        var turnPassed = outcome.State.TurnNumber != _state.TurnNumber;
        _state = outcome.State;
        _prompt = null;
        foreach (var emitted in outcome.Events) Count(emitted.Event);

        // A player who has finished has nothing more to miss.
        if (HasFinished(previous)) (previous.WarningEnds, previous.ReturnEnds) = (null, null);
        if (IsDecided())
        {
            SendUpdates(outcome.Events, now);
            End(_lastPlayer is { } last && !HasFinished(last) ? MatchEndReason.PlayersLeft
                : IsOverByLimit ? MatchEndReason.RoundLimit : MatchEndReason.AllPawnsHome);
            return false;
        }

        // Every action of a player gives new time. What the server plays for them does not, except an extra roll.
        var hasNewTime = !isAutomatic || turnPassed || outcome.Events.Any(e => e.Event is ExtraRollGranted);
        if (hasNewTime) _turnEnds = now + _timing.Turn;
        var continues = isAutomatic && !hasNewTime;
        if (!continues) AskForDecision(now);
        SendUpdates(outcome.Events, now);

        if (turnPassed)
        {
            if (!_activePlayerIsPresent) Warn(previous, now);
            _activePlayerIsPresent = false;
        }
        return continues;
    }

    private void Count(GameEvent happened)
    {
        switch (happened)
        {
            case PawnCaptured captured:
                Add(captured.Pawn.Seat, lost: 1);
                // A bleeding Berserker captures itself, which is the player's own pawn.
                if (captured.CapturedBy.Seat != captured.Pawn.Seat) Add(captured.CapturedBy.Seat, captured: 1);
                break;
            case PawnReachedHome reached:
                Add(reached.Pawn.Seat, home: 1);
                break;
        }

        void Add(int index, int captured = 0, int lost = 0, int home = 0)
        {
            var seat = _seats[index];
            if (seat.HasLeft) return;
            var score = seat.Score;
            seat.Score = (score.Captured + captured, score.Lost + lost, score.Home + home);
        }
    }

    private void Warn(Seat seat, TimeSpan now)
    {
        if (seat.Controller == SeatController.Bot || seat.WarningEnds is not null || HasFinished(seat)) return;
        seat.WarningEnds = now + _timing.Warning;
        Send(seat, new InactivityWarning(_match, Milliseconds(_timing.Warning)));
    }

    private void AskForDecision(TimeSpan now)
    {
        if (Active.Controller == SeatController.Bot) _botActsAt = now + _timing.BotDecision;
        else _prompt = new ActionPrompt(++Active.LastActionNumber, _rules.GetLegalActions(_state));
    }

    private void End(MatchEndReason reason)
    {
        Ending = new MatchEnded(_match, reason == MatchEndReason.Aborted ? [] : Places(), reason);
        SendToAll(Ending);

        if (reason == MatchEndReason.Aborted) return;
        foreach (var seat in _seats.Where(seat => seat is { IsBot: false, HasLeft: false, Controller: SeatController.Bot }))
        {
            // Staying away until the end is the same as leaving. When the others left first, the player could still have returned.
            if (reason != MatchEndReason.PlayersLeft && !HasFinished(seat)) AddLeaver(seat);
            // No penalty, but what the bot won is not theirs.
            else _forfeiters.Add(seat.Player.Player);
        }
    }

    private void SendUpdates(IReadOnlyList<EmittedEvent> events, TimeSpan now)
    {
        foreach (var seat in _seats)
        {
            var visible = events.Where(e => e.OnlyVisibleToSeat is null || e.OnlyVisibleToSeat == seat.Index)
                .Select(e => e.Event).ToArray();
            // Even an empty message would reveal that something hidden happened.
            if (visible.Length == 0) continue;

            Send(seat, new MatchUpdate(
                _match, seat.LastEvent + 1, visible, _rules.GetView(_state, seat.Index), TurnTimeLeft(now), PromptFor(seat)));
            seat.LastEvent += visible.Length;
        }
    }

    private void SendSnapshot(Seat seat, TimeSpan now) => Send(seat, new MatchSnapshot(
        _match,
        [.. _seats.Select(s => new MatchSeat(s.Index, s.Player, s.Controller, s.IsBot, ReturnTimeLeft(s, now)))],
        _rules.GetView(_state, seat.Index),
        seat.LastEvent,
        TurnTimeLeft(now),
        PromptFor(seat),
        Mode));

    private ActionPrompt? PromptFor(Seat seat) => seat == Active ? _prompt : null;

    private int TurnTimeLeft(TimeSpan now) =>
        Milliseconds(_openingEvents is not null ? _timing.Intro + _timing.Turn : _turnEnds > now ? _turnEnds - now : TimeSpan.Zero);

    private static int? ReturnTimeLeft(Seat seat, TimeSpan now) => seat.ReturnEnds is { } ends ? Milliseconds(ends - now) : null;

    private static int Milliseconds(TimeSpan time) => (int)time.TotalMilliseconds;

    private void Send(Seat seat, ServerMessage message)
    {
        if (seat is { IsBot: false, HasLeft: false }) _messages.Add((seat.Player.Player, message));
    }

    private void SendToAll(ServerMessage message)
    {
        foreach (var seat in _seats) Send(seat, message);
    }
}

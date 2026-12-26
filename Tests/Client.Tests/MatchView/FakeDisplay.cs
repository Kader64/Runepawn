using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.Tests.MatchView;

/// <summary>A board that only remembers where pawns stand. Animations wait on the timeline, like on the real one.</summary>
internal sealed class FakeStage : IMatchStage
{
    public Timeline Timeline { get; } = new();
    public Dictionary<PawnRef, PawnLocation> Pawns { get; } = [];
    public Dictionary<(PawnRef Pawn, StatusEffectId Effect), int?> Effects { get; } = [];
    public HashSet<(BoardObjectKind Kind, int TrackIndex)> Objects { get; } = [];
    public List<string> Played { get; } = [];
    public float Speed { get; private set; } = 1;

    /// <summary>Differences between what the events showed and the state after them.</summary>
    public List<string> Corrections { get; } = [];

    public void ShowState(GameView view)
    {
        foreach (var pawn in view.Seats.SelectMany(s => s.Pawns))
        {
            if (Pawns.TryGetValue(pawn.Pawn, out var shown) && shown != pawn.Location)
                Corrections.Add($"turn {view.TurnNumber}: {pawn.Pawn} shown at {shown}, is at {pawn.Location}");
            Pawns[pawn.Pawn] = pawn.Location;

            var effects = pawn.Effects.Select(e => (e.Id, e.TurnsLeft)).ToHashSet();
            var shownEffects = Effects.Where(e => e.Key.Pawn == pawn.Pawn).Select(e => (e.Key.Effect, e.Value)).ToList();
            if (Played.Count > 0 && !effects.SetEquals(shownEffects))
                Corrections.Add($"turn {view.TurnNumber}: {pawn.Pawn} shown with {string.Join(", ", shownEffects)}, has {string.Join(", ", effects)}");
            foreach (var (effect, _) in shownEffects) RemoveEffect(pawn.Pawn, effect);
            foreach (var (effect, turns) in effects) SetEffect(pawn.Pawn, effect, turns);
        }

        var objects = BoardObject.In(view).Select(thing => (thing.Kind, thing.TrackIndex)).ToHashSet();
        if (Played.Count > 0 && !objects.SetEquals(Objects)) Corrections.Add($"turn {view.TurnNumber}: wrong things on the board");
        Objects.Clear();
        Objects.UnionWith(objects);
    }

    public Task RollDiceAsync(int seat, int value, bool isSure, CancellationToken cancellation) => Play($"roll {value}{(isSure ? " for sure" : "")}", cancellation);

    public async Task MovePawnAsync(PawnRef pawn, PawnLocation from, PawnLocation to, CancellationToken cancellation)
    {
        await Play($"move {pawn.Seat}.{pawn.Slot}", cancellation);
        Pawns[pawn] = to;
    }

    public async Task LeaveBaseAsync(PawnRef pawn, PawnLocation to, CancellationToken cancellation)
    {
        await Play("leave", cancellation);
        Pawns[pawn] = to;
    }

    public async Task TeleportAsync(IReadOnlyList<(PawnRef Pawn, PawnLocation To)> pawns, CancellationToken cancellation)
    {
        await Play("teleport", cancellation);
        foreach (var (pawn, to) in pawns) Pawns[pawn] = to;
    }

    public async Task CaptureAsync(PawnRef pawn, CancellationToken cancellation)
    {
        await Play("capture", cancellation);
        Pawns[pawn] = new PawnLocation(PawnZone.StartBase, 0);
    }

    public async Task RebornAsync(PawnRef pawn, PawnLocation to, CancellationToken cancellation)
    {
        await Play("reborn", cancellation);
        Pawns[pawn] = to;
    }

    public Task ReachHomeAsync(PawnRef pawn, CancellationToken cancellation) => Play("home", cancellation);

    public Task UseAbilityAsync(PawnRef pawn, AbilityId ability, PawnRef? target, CancellationToken cancellation) =>
        Play($"ability {ability}", cancellation);

    public Task UseCommanderAsync(int seat, CommanderId commander, PawnRef? pawn, PawnRef? target, CancellationToken cancellation) => Play($"commander {commander}", cancellation);

    public void SetEffect(PawnRef pawn, StatusEffect effect) => Effects[(pawn, effect.Id)] = effect.TurnsLeft;
    public void CountEffect(PawnRef pawn, StatusEffectId effect, int turnsLeft) => Effects[(pawn, effect)] = turnsLeft;

    public void RemoveEffect(PawnRef pawn, StatusEffectId effect) => Effects.Remove((pawn, effect));

    public void SetStacks(PawnRef pawn, int stacks) => Played.Add($"stacks {stacks}");

    public void PutObject(BoardObjectKind kind, int trackIndex, int ownerSeat) => Objects.Add((kind, trackIndex));

    public void RemoveObject(int trackIndex) => Objects.RemoveWhere(thing => thing.TrackIndex == trackIndex);

    public async Task UseObjectAsync(int trackIndex, CancellationToken cancellation)
    {
        await Play("object", cancellation);
        RemoveObject(trackIndex);
    }

    public void Celebrate(int seat) => Played.Add("celebrate");
    public Task PlayEndingAsync(int seat, bool isFestive, CancellationToken cancellation) => Play($"ending {seat}", cancellation);
    public Task WaitAsync(double seconds, CancellationToken cancellation) => Timeline.WaitAsync(seconds, cancellation);
    public void SetSpeed(float speed) => Speed = speed;

    private Task Play(string what, CancellationToken cancellation)
    {
        Played.Add(what);
        return Timeline.WaitAsync(1, cancellation);
    }
}

/// <param name="stage">Remembers also the rolls of the viewer, whose die is a part of the panels.</param>
internal sealed class FakeHud(FakeStage stage) : IMatchHud
{
    public GameView? View { get; private set; }
    public IReadOnlyList<LegalAction> LegalActions { get; private set; } = [];
    public long TurnEndsAt { get; private set; }
    public List<int> Intros { get; } = [];
    public bool IsUncovered { get; private set; }
    public List<ErrorCode> Errors { get; } = [];
    public long? WarningEndsAt { get; private set; }
    public Dictionary<int, SeatController> Controllers { get; } = [];
    public bool Online { get; private set; } = true;
    public MatchProblem? Problem { get; private set; }
    public MatchEnding? Ending { get; private set; }
    public (int? Winner, MatchEndReason Reason)? Result { get; private set; }

    public void ShowSeats(IReadOnlyList<MatchSeat> seats, int viewerSeat, bool amongFriends = false)
    {
        foreach (var seat in seats) Controllers[seat.Seat] = seat.Controller;
    }

    public void ShowCatalog(CatalogResponse catalog) { }

    public Task ShowIntroAsync(int startingSeat, CancellationToken cancellation)
    {
        Intros.Add(startingSeat);
        return stage.Timeline.WaitAsync(1, cancellation);
    }

    public void UncoverBoard() => IsUncovered = true;
    public void ShowActiveSeat(int seat) { }
    public bool ShowRound(int round) => false;
    public Task RollDiceAsync(int value, bool isSure, CancellationToken cancellation) => stage.RollDiceAsync(0, value, isSure, cancellation);

    public void ShowState(GameView view, IReadOnlyList<LegalAction> legalActions, long turnEndsAt) =>
        (View, LegalActions, TurnEndsAt) = (view, legalActions, turnEndsAt);

    public void Announce(string key, params object[] args) { }
    public bool ShowFinished(int seat, int place) => false;
    public void ShowTimeUp() => stage.Played.Add("time up");
    public void ShowEnding(MatchEnding ending) => Ending = ending;
    public void ShowError(ErrorCode error) => Errors.Add(error);
    public void ShowInactivityWarning(long? endsAt) => WarningEndsAt = endsAt;
    public void ShowController(int seat, SeatController controller, int? returnTimeLeftMs) => Controllers[seat] = controller;
    public void ShowOnline(bool online) => Online = online;
    public void ShowProblem(MatchProblem? problem, ErrorCode? error = null) => Problem = problem;
    public void ShowResult(IReadOnlyList<int> places, MatchEndReason reason) => Result = (places.Count > 0 ? places[0] : null, reason);
}

internal sealed class FakeBus : IClientEventBus
{
    private readonly Dictionary<Type, List<Action<IClientEvent>>> _handlers = [];

    public int Subscriptions => _handlers.Values.Sum(h => h.Count);

    public void Publish(IClientEvent clientEvent)
    {
        foreach (var handler in _handlers.GetValueOrDefault(clientEvent.GetType(), []).ToArray()) handler(clientEvent);
    }

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IClientEvent
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var handlers)) handlers = _handlers[typeof(TEvent)] = [];
        Action<IClientEvent> wrapper = e => handler((TEvent)e);
        handlers.Add(wrapper);
        return new Subscription(() => handlers.Remove(wrapper));
    }

    private sealed class Subscription(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}

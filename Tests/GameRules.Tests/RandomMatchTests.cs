using System.Collections.Concurrent;
using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

using Abilities = Runepawn.Contracts.Common.Abilities;

/// <summary>Plays whole matches with random loadouts, rolls and actions, and checks every state on the way.</summary>
public sealed class RandomMatchTests
{
    private const int Matches = 10_000;
    private const int MaxActions = 50_000;

    private static readonly IGameRules Rules = new GameRulesEngine(Rulebook.Create(GameBalance.Load()));

    [Fact]
    public void Random_matches_finish_without_an_invalid_state()
    {
        var seen = new ConcurrentDictionary<Type, bool>();
        Parallel.For(0, Matches, seed => PlayMatch(seed, seen));

        // Without this the matches could pass while never reaching some rule. GameStarted comes from CreateGame,
        // and AbilityBlocked has no use yet, because an immune pawn is never a legal target.
        // StacksChanged is a contract only: the pawns that gain stacks come in the next change, which removes this exception.
        var expected = typeof(GameEvent).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(GameEvent)) && type != typeof(GameStarted) && type != typeof(AbilityBlocked)
                && type != typeof(StacksChanged));
        Assert.Empty(expected.Except(seen.Keys));
    }

    [Fact]
    public void Same_actions_and_rolls_give_the_same_match()
    {
        for (var seed = 0; seed < 20; seed++)
            Assert.Equal(JsonSerializer.Serialize(PlayMatch(seed)), JsonSerializer.Serialize(PlayMatch(seed)));
    }

    private static GameState PlayMatch(int seed, ConcurrentDictionary<Type, bool>? seen = null)
    {
        var random = new Random(seed);
        var game = Rules.CreateGame(new MatchSetup([RandomLoadout(random), RandomLoadout(random)], random.Next(2)));
        var state = game.State;
        var replay = new Replay(state);

        for (var i = 0; state.Phase != TurnPhase.Finished; i++)
        {
            Assert.True(i < MaxActions, $"Match {seed} does not end.");
            var legal = Rules.GetLegalActions(state);
            Assert.NotEmpty(legal);
            var choice = legal[random.Next(legal.Count)];
            int? dice = choice.Action is RollDice or RerollDice ? random.Next(1, 7) : null;

            var result = Rules.Apply(state, state.ActiveSeat, choice.Action, dice);
            Assert.True(result.IsSuccess, $"Match {seed}: {result.Error}");
            var events = result.Value.Events;

            CheckState(result.Value.State);
            CheckPreview(choice, events);
            CheckSecrecy(events);
            replay.Play(events);
            replay.AssertMatches(result.Value.State);
            if (seen is not null) foreach (var e in events) seen.TryAdd(e.Event.GetType(), true);

            state = result.Value.State;
        }

        Assert.Empty(Rules.GetLegalActions(state));
        Assert.All(state.Seats[state.WinnerSeat!.Value].Pawns, pawn => Assert.Equal(PawnZone.Home, pawn.Location.Zone));
        return state;
    }

    private static Contracts.Loadout.MatchLoadout RandomLoadout(Random random)
    {
        var pawns = Mvp.ToArray();
        random.Shuffle(pawns);
        return Catalog.Loadout(pawns.Take(Board.PawnsPerPlayer));
    }

    private static void CheckState(GameState state)
    {
        var pawns = state.Seats.SelectMany(seat => seat.Pawns).ToArray();
        foreach (var pawn in pawns)
        {
            Assert.Equal(pawn.Steps is { } steps ? Track.Locate(pawn.Pawn.Seat, steps) : new PawnLocation(PawnZone.StartBase, 0), pawn.Location);
            Assert.True(pawn.AbilityUsesLeft is null or >= 0);
            Assert.True(!pawn.LeftBaseThisTurn || pawn.Pawn.Seat == state.ActiveSeat);
            Assert.True(pawn.Effects.Count == 0 || (pawn.Effects.Count == 1 && pawn.Location.Zone == PawnZone.Track && pawn.Type != Jester));
            Assert.All(pawn.Effects, effect => Assert.InRange(effect.TurnsLeft, 1, 6));
        }

        foreach (var traps in state.Traps.GroupBy(trap => trap.Owner))
        {
            var owner = state.Seats[traps.Key.Seat].Pawns[traps.Key.Slot];
            Assert.Equal(Trapper, owner.Type);
            Assert.True(owner.Location.Zone is PawnZone.Track or PawnZone.HomeLane);
            Assert.True(traps.Count() + owner.AbilityUsesLeft <= 3);
            Assert.DoesNotContain(traps, trap => Board.DuelStartTiles.Contains(trap.TrackIndex));
            Assert.Equal(traps.Count(), traps.DistinctBy(trap => trap.TrackIndex).Count());
        }

        var places = pawns.Where(pawn => pawn.Location.Zone is PawnZone.Track or PawnZone.HomeLane)
            .Select(pawn => (pawn.Location, Lane: pawn.Location.Zone == PawnZone.HomeLane ? pawn.Pawn.Seat : -1)).ToArray();
        Assert.Equal(places.Length, places.Distinct().Count());
    }

    /// <summary>The preview shown to the player comes true, unless a hidden trap works.</summary>
    private static void CheckPreview(LegalAction choice, IReadOnlyList<EmittedEvent> events)
    {
        if (events.Any(e => e.Event is TrapTriggered)) return;

        PawnLocation? destination = null;
        foreach (var e in events)
            destination = e.Event switch
            {
                PawnMoved moved => moved.To,
                PawnLeftBase left => left.To,
                PawnTeleported teleported => teleported.To,
                PawnsSwapped swapped => swapped.FirstTo,
                _ => destination,
            };
        Assert.Equal(choice.Destination, destination);
        Assert.Equal(choice.Captures, events.Select(e => e.Event).OfType<PawnCaptured>().Where(c => c.Cause == CaptureCause.Move).Select(c => c.Pawn));
    }

    private static void CheckSecrecy(IReadOnlyList<EmittedEvent> events)
    {
        foreach (var (gameEvent, seat) in events)
        {
            int? owner = gameEvent switch
            {
                TrapPlaced placed => placed.Owner.Seat,
                TrapRemoved removed => removed.Owner.Seat,
                AbilityUsed used when used.Ability == Abilities.PlaceTrap => used.Pawn.Seat,
                _ => null,
            };
            Assert.Equal(owner, seat);
        }
    }

    /// <summary>Rebuilds the board from events alone, the way MatchView does.</summary>
    private sealed class Replay(GameState start)
    {
        private readonly Dictionary<PawnRef, PawnLocation> _pawns =
            start.Seats.SelectMany(seat => seat.Pawns).ToDictionary(pawn => pawn.Pawn, pawn => pawn.Location);
        private readonly Dictionary<PawnRef, int> _poison = [];
        private readonly HashSet<(PawnRef, int)> _traps = [];
        private int _activeSeat = start.ActiveSeat;

        public void Play(IEnumerable<EmittedEvent> events)
        {
            foreach (var (gameEvent, _) in events)
                switch (gameEvent)
                {
                    case PawnLeftBase e: _pawns[e.Pawn] = e.To; break;
                    case PawnMoved e: Assert.Equal(_pawns[e.Pawn], e.From); _pawns[e.Pawn] = e.To; break;
                    case PawnTeleported e: Assert.Equal(_pawns[e.Pawn], e.From); _pawns[e.Pawn] = e.To; break;
                    case PawnsSwapped e: (_pawns[e.First], _pawns[e.Second]) = (e.FirstTo, e.SecondTo); break;
                    case PawnCaptured e: Assert.Equal(_pawns[e.Pawn], e.From); _pawns[e.Pawn] = new(PawnZone.StartBase, 0); break;
                    case EffectApplied e: _poison.Add(e.Pawn, e.Effect.TurnsLeft); break;
                    case EffectTicked e: _poison[e.Pawn] = e.TurnsLeft; break;
                    case EffectRemoved e: Assert.True(_poison.Remove(e.Pawn)); break;
                    case TrapPlaced e: Assert.True(_traps.Add((e.Owner, e.TrackIndex))); break;
                    case TrapTriggered e: Assert.True(_traps.Remove((e.Owner, e.TrackIndex))); break;
                    case TrapRemoved e: Assert.True(_traps.Remove((e.Owner, e.TrackIndex))); break;
                    case TurnStarted e: _activeSeat = e.Seat; break;
                }
        }

        public void AssertMatches(GameState state)
        {
            foreach (var pawn in state.Seats.SelectMany(seat => seat.Pawns))
            {
                Assert.Equal(pawn.Location, _pawns[pawn.Pawn]);
                Assert.Equal(pawn.Effects.Count > 0 ? pawn.Effects[0].TurnsLeft : 0, _poison.GetValueOrDefault(pawn.Pawn));
            }
            Assert.True(_traps.SetEquals(state.Traps.Select(trap => (trap.Owner, trap.TrackIndex))));
            Assert.Equal(state.ActiveSeat, _activeSeat);
        }
    }
}

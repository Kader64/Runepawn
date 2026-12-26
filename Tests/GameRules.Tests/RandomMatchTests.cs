using System.Collections.Concurrent;
using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

using Abilities = Runepawn.Contracts.Common.Abilities;

/// <summary>Plays whole matches with random loadouts, rolls and actions, and checks every state on the way.</summary>
[Trait("Category", "Long")]
public sealed class RandomMatchTests
{
    private const int Matches = 10_000;
    private const int RealBalanceMatches = 2_000;
    private const int LargeMatches = 1_000;
    private const int MaxActions = 50_000;

    [Fact]
    public void Random_matches_finish_without_an_invalid_state()
    {
        var seen = new ConcurrentDictionary<Type, bool>();
        Parallel.For(0, Matches, seed => PlayMatch(Characters.Pinned, seed, seen));

        // Without this the matches could pass while never reaching some rule. GameStarted comes from CreateGame,
        // and AbilityBlocked has no use yet, because an immune pawn is never a legal target.
        var expected = typeof(GameEvent).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(GameEvent)) && type != typeof(GameStarted) && type != typeof(AbilityBlocked));
        Assert.Empty(expected.Except(seen.Keys));
    }

    /// <summary>Whatever numbers the balance file has now, matches must end and stay valid.</summary>
    [Fact]
    public void Random_matches_finish_with_the_real_balance() =>
        Parallel.For(0, RealBalanceMatches, seed => PlayMatch(Characters.Real, seed));

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void Random_matches_of_more_players_finish_without_an_invalid_state(int players) =>
        Parallel.For(0, LargeMatches, seed => PlayMatch(seed % 2 == 0 ? Characters.Pinned : Characters.Real, seed, players: players));

    [Fact]
    public void Same_actions_and_rolls_give_the_same_match()
    {
        for (var seed = 0; seed < 20; seed++)
            Assert.Equal(JsonSerializer.Serialize(PlayMatch(Characters.Pinned, seed)), JsonSerializer.Serialize(PlayMatch(Characters.Pinned, seed)));
    }

    private static GameState PlayMatch(Characters characters, int seed, ConcurrentDictionary<Type, bool>? seen = null, int players = 2)
    {
        var random = new Random(seed);
        IGameRules rules = new GameRulesEngine(characters.Rulebook);
        var game = rules.CreateGame(new MatchSetup(
            [.. Enumerable.Range(0, players).Select(_ => RandomLoadout(characters, random))], random.Next(players)));
        var state = game.State;
        var replay = new Replay(state);

        for (var i = 0; state.Phase != TurnPhase.Finished; i++)
        {
            Assert.True(i < MaxActions, $"Match {seed} does not end.");
            Assert.True(state.Round <= rules.GetView(state, 0).LastRound);
            Assert.DoesNotContain(state.ActiveSeat, state.FinishedSeats);
            var legal = rules.GetLegalActions(state);
            Assert.NotEmpty(legal);
            var sensible = legal.Where(option => !IsHopeless(state, option.Action)).ToList();
            var choice = sensible[random.Next(sensible.Count)];
            int? dice = choice.Action is RollDice or RerollDice ? random.Next(1, 7) : null;

            var result = rules.Apply(state, state.ActiveSeat, choice.Action, dice, random.Next);
            Assert.True(result.IsSuccess, $"Match {seed}: {result.Error}");
            var events = result.Value.Events;

            CheckState(characters.Balance, result.Value.State);
            CheckPreview(choice, state.ActiveSeat, events);
            // The rules have no secrets now.
            Assert.All(events, e => Assert.Null(e.OnlyVisibleToSeat));
            replay.Play(events);
            replay.AssertMatches(result.Value.State);
            if (seen is not null) foreach (var e in events) seen.TryAdd(e.Event.GetType(), true);

            state = result.Value.State;
        }

        Assert.Empty(rules.GetLegalActions(state));
        Assert.Equal(Enumerable.Range(0, players), state.Places.Order());
        Assert.Equal(state.FinishedSeats, state.Places.Take(state.FinishedSeats.Count));
        // Everyone brings their pawns home except the last player, unless the turns run out first.
        Assert.True(state.FinishedSeats.Count == players - 1 || state.Round == rules.GetView(state, 0).LastRound);
        Assert.All(state.Seats, seat => Assert.Equal(
            state.FinishedSeats.Contains(seat.Seat), seat.Pawns.All(pawn => pawn.Location.Zone == PawnZone.Home)));
        return state;
    }

    /// <summary>
    /// A Berserker that always rages at once never comes home, so such a match has no end. The random player waits until home is near.
    /// </summary>
    private static bool IsHopeless(GameState state, GameAction action) =>
        action is UseAbility { Pawn: var pawn } && state.Seats[pawn.Seat].Pawns[pawn.Slot] is { Steps: < Board.HomeSteps / 2 } user && user.Type == Berserker;

    private static Contracts.Loadout.MatchLoadout RandomLoadout(Characters characters, Random random)
    {
        var pawns = characters.Pawns.ToArray();
        random.Shuffle(pawns);
        return characters.Loadout(random.Next(2) == 0 ? Characters.Oracle : Characters.Herald, pawns.Take(Board.PawnsPerPlayer));
    }

    private static void CheckState(GameBalance balance, GameState state)
    {
        var souls = balance.Of(Abilities.SoulHarvest).Value($"soulsFor{state.Seats.Count}Players");
        var longestMoves = new Dictionary<StatusEffectId, int>
        {
            [StatusEffects.ExtraRoll] = balance.Of(Abilities.Rage).Value("extraRolls"),
            [StatusEffects.Speed] = balance.Of(Abilities.ForwardOrder).Value("speedMoves"),
            [StatusEffects.Slowed] = Math.Max(balance.Of(Abilities.CallOfTheSea).Value("slowMoves"), balance.Of(Abilities.Backstab).Value("slowMoves")),
        };
        var longestTurns = new[]
        {
            balance.Of(Abilities.ToxicShot).Value("poisonTurns"),
            balance.Of(Abilities.Charge).Value("stunTurns") + 1,
            balance.Of(Abilities.Snowball).Value("stunTurns"),
            balance.Of(Abilities.Brew).Value("shieldTurns") + 1,
            balance.Of(Abilities.Rage).Value("bleedingTurns"),
            balance.Of(Abilities.RuneOfProtection).Value("shieldTurns") + 1,
        }.Max();
        var rebirth = balance.Of(Abilities.Rebirth);
        var stacksOfPhoenix = Math.Ceiling((100.0 - rebirth.Value("chance")) / rebirth.Value("chancePerStack"));
        var pawns = state.Seats.SelectMany(seat => seat.Pawns).ToArray();
        foreach (var pawn in pawns)
        {
            Assert.Equal(pawn.Steps switch
            {
                null => new PawnLocation(PawnZone.StartBase, 0),
                Board.HomeSteps => new PawnLocation(PawnZone.Home, pawn.Location.Index),
                { } steps => Track.Locate(state.Seats.Count, pawn.Pawn.Seat, steps),
            }, pawn.Location);
            Assert.InRange(pawn.Location.Zone == PawnZone.Home ? pawn.Location.Index : 0, 0, Board.PawnsPerPlayer - 1);
            Assert.True(pawn.StepsBeforeMove is null || pawn.Steps is not null);
            Assert.True(pawn.AbilityUsesLeft is null or >= 0 && pawn.AbilityUsesLeft <= (pawn.AbilityUses ?? 0) || pawn.AbilityUses is null);
            Assert.True(!pawn.LeftBaseThisTurn || pawn.Pawn.Seat == state.ActiveSeat);
            Assert.True(pawn.Effects.Count == 0 || pawn.Location.Zone == PawnZone.Track);
            Assert.All(pawn.Effects, effect => Assert.True(pawn.Type != Jester || effect.Id == StatusEffects.Shield || effect.Id == StatusEffects.Speed));
            Assert.True(pawn.Type == Berserker || pawn.Effects.All(effect => effect.Id != StatusEffects.Bleeding));
            Assert.Equal(pawn.Effects.Count, pawn.Effects.DistinctBy(effect => effect.Id).Count());
            Assert.Equal(pawn.Type == SoulCollector ? souls : pawn.Type == Phoenix ? (int?)stacksOfPhoenix : null, pawn.MaxStacks);
            Assert.True(pawn.Stacks == 0 || (pawn.Location.Zone != PawnZone.StartBase && ((pawn.Type == SoulCollector && pawn.Stacks < souls) || (pawn.Type == Phoenix && pawn.Stacks <= stacksOfPhoenix))));
            Assert.All(pawn.Effects, effect =>
            {
                Assert.Equal((SoulCollector, StatusEffects.ExtraRoll) == (pawn.Type, effect.Id), effect.TurnsLeft is null);
                if (effect.TurnsLeft is { } left) Assert.InRange(left, 1, longestMoves.GetValueOrDefault(effect.Id, longestTurns));
                else Assert.Equal((SoulCollector, StatusEffects.ExtraRoll, 0), (pawn.Type, effect.Id, pawn.Stacks));
            });
        }

        foreach (var seat in state.Seats)
        {
            Assert.Equal(seat.WaitingEffects.Distinct(), seat.WaitingEffects);
            Assert.Equal(seat.Pawns.All(pawn => pawn.Location.Zone is PawnZone.StartBase or PawnZone.Home), seat.TurnsToSureSix is not null);
            Assert.True(seat.TurnsToSureSix is null or >= 0);
        }

        var objects = state.Traps.Select(trap => (trap.Owner, trap.TrackIndex, Type: Trapper))
            .Concat(state.Fires.Select(fire => (fire.Owner, fire.TrackIndex, Type: Inferno))).ToArray();
        Assert.All(state.Fires, fire => Assert.InRange(fire.TurnsLeft, 1, balance.Of(Abilities.EternalFlame).ByPlayers("fireTurns")[state.Seats.Count]));
        foreach (var (ownerRef, trackIndex, type) in objects)
        {
            var owner = state.Seats[ownerRef.Seat].Pawns[ownerRef.Slot];
            Assert.Equal(type, owner.Type);
            Assert.Equal(PawnZone.Track, owner.Location.Zone);
            Assert.DoesNotContain(trackIndex, Board.StartTiles[state.Seats.Count]);
        }
        Assert.Equal(objects.Length, objects.DistinctBy(thing => thing.TrackIndex).Count());

        var places = pawns.Where(pawn => pawn.Location.Zone is PawnZone.Track or PawnZone.Home)
            .Select(pawn => (pawn.Location, Home: pawn.Location.Zone == PawnZone.Home ? pawn.Pawn.Seat : -1)).ToArray();
        Assert.Equal(places.Length, places.Distinct().Count());
    }

    /// <summary>The preview shown to the player comes true, also when a trap works.</summary>
    private static void CheckPreview(LegalAction choice, int seat, IReadOnlyList<EmittedEvent> events)
    {
        PawnLocation? destination = null;
        // A Siren can pull pawns once the action has ended the turn.
        foreach (var e in events.TakeWhile(e => e.Event is not TurnStarted))
            destination = e.Event switch
            {
                // A Chronomancer or a Boatswain moves an enemy, not itself.
                PawnMoved moved when moved.Pawn.Seat == seat => moved.To,
                PawnLeftBase left => left.To,
                PawnTeleported teleported => teleported.To,
                PawnsSwapped swapped => swapped.FirstTo,
                _ => destination,
            };
        Assert.Equal(choice.Destination, destination);
        Assert.Equal(choice.Captures, events.Select(e => e.Event).OfType<PawnCaptured>().Where(c => c.Cause is CaptureCause.Move or CaptureCause.Charge or CaptureCause.Hook).Select(c => c.Pawn));
    }

    /// <summary>Rebuilds the board from events alone, the way MatchView does.</summary>
    private sealed class Replay(GameState start)
    {
        private readonly Dictionary<PawnRef, PawnLocation> _pawns =
            start.Seats.SelectMany(seat => seat.Pawns).ToDictionary(pawn => pawn.Pawn, pawn => pawn.Location);
        private readonly Dictionary<(PawnRef, StatusEffectId), int?> _effects = [];
        private readonly Dictionary<PawnRef, int> _stacks = [];
        private readonly HashSet<(PawnRef, int)> _traps = [];
        private readonly HashSet<(PawnRef, int)> _fires = [];
        private readonly HashSet<(int, StatusEffectId)> _waiting = [];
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
                    case PawnCaptured e: Assert.Equal(_pawns[e.Pawn], e.From); _pawns[e.Pawn] = new(PawnZone.StartBase, 0); _stacks.Remove(e.Pawn); break;
                    case PawnReborn e: Assert.Equal(new(PawnZone.StartBase, 0), _pawns[e.Pawn]); _pawns[e.Pawn] = e.To; break;
                    case WaitingEffectAdded e: _waiting.Add((e.Seat, e.Effect)); break;
                    case WaitingEffectUsed e: Assert.True(_waiting.Remove((e.Seat, e.Effect))); break;
                    case StacksChanged e: _stacks[e.Pawn] = e.Stacks; break;
                    case EffectApplied e: _effects.Add((e.Pawn, e.Effect.Id), e.Effect.TurnsLeft); break;
                    case EffectTicked e: _effects[(e.Pawn, e.Effect)] = e.TurnsLeft; break;
                    case EffectRemoved e: Assert.True(_effects.Remove((e.Pawn, e.Effect))); break;
                    case TrapPlaced e: Assert.True(_traps.Add((e.Owner, e.TrackIndex))); break;
                    case TrapTriggered e: Assert.True(_traps.Remove((e.Owner, e.TrackIndex))); break;
                    case TrapRemoved e: Assert.True(_traps.Remove((e.Owner, e.TrackIndex))); break;
                    case FirePlaced e: Assert.True(_fires.Add((e.Owner, e.TrackIndex))); break;
                    case FireRemoved e: Assert.True(_fires.Remove((e.Owner, e.TrackIndex))); break;
                    case TurnStarted e: _activeSeat = e.Seat; break;
                }
        }

        public void AssertMatches(GameState state)
        {
            foreach (var pawn in state.Seats.SelectMany(seat => seat.Pawns))
            {
                Assert.Equal(pawn.Location, _pawns[pawn.Pawn]);
                Assert.Equal(pawn.Stacks, _stacks.GetValueOrDefault(pawn.Pawn));
                foreach (var effect in pawn.Effects) Assert.Equal(effect.TurnsLeft, _effects[(pawn.Pawn, effect.Id)]);
            }
            Assert.Equal(state.Seats.SelectMany(seat => seat.Pawns).Sum(pawn => pawn.Effects.Count), _effects.Count);
            Assert.True(_traps.SetEquals(state.Traps.Select(trap => (trap.Owner, trap.TrackIndex))));
            Assert.True(_fires.SetEquals(state.Fires.Select(fire => (fire.Owner, fire.TrackIndex))));
            Assert.True(_waiting.SetEquals(state.Seats.SelectMany(seat => seat.WaitingEffects.Select(effect => (seat.Seat, effect)))));
            Assert.Equal(state.ActiveSeat, _activeSeat);
        }
    }
}

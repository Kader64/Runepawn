using System.IO.Compression;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Server.GameRules;

// Records the matches that MatchView's tests play back. Run it after a change to the rules or the board:
//   dotnet run -c Release --project Tests/Client.MatchRecorder
// It plays many random matches and keeps the shortest one that ends before the turn limit, with the most kinds of events.
// The matches of 3 and 4 players are there for their boards, so fewer are enough.

const int TurnMs = 20_000;

var rules = new ServiceCollection().AddGameRules().BuildServiceProvider().GetRequiredService<IGameRules>();
var oracle = new CommanderDefinition(Commanders.Oracle, "commander.oracle.name", "commander.oracle.description", null, CooldownTurns: 3);
var herald = new CommanderDefinition(Commanders.Herald, "commander.herald.name", "commander.herald.description", null);
var wolf = Pawn(PawnTypes.Wolf, Abilities.Scent, AbilityKind.Passive, null);
var wizard = Pawn(PawnTypes.Wizard, Abilities.Teleport, AbilityKind.ActiveTurn, 2);
var poisoner = Pawn(PawnTypes.Poisoner, Abilities.ToxicShot, AbilityKind.Active, 1);
var trapper = Pawn(PawnTypes.Trapper, Abilities.PlaceTrap, AbilityKind.Active, 3);
var assassin = Pawn(PawnTypes.Assassin, Abilities.Backstab, AbilityKind.Active, 1);
var inferno = Pawn(PawnTypes.Inferno, Abilities.EternalFlame, AbilityKind.Passive, null);
var chivalry = Pawn(PawnTypes.Chivalry, Abilities.Charge, AbilityKind.ActiveTurn, 1);
var siren = Pawn(PawnTypes.Siren, Abilities.CallOfTheSea, AbilityKind.Passive, null);
var jester = Pawn(PawnTypes.Jester, Abilities.FoolsImmunity, AbilityKind.Passive, null);
var berserker = Pawn(PawnTypes.Berserker, Abilities.Rage, AbilityKind.Active, 1);
var snowman = Pawn(PawnTypes.Snowman, Abilities.Snowball, AbilityKind.Active, null, new() { [2] = 5, [3] = 4, [4] = 3 });
var phoenix = Pawn(PawnTypes.Phoenix, Abilities.Rebirth, AbilityKind.Passive, null);
var alchemist = Pawn(PawnTypes.Alchemist, Abilities.Brew, AbilityKind.Active, null, Always(3));
var shaman = Pawn(PawnTypes.Shaman, Abilities.AncestralSpirits, AbilityKind.Passive, null);
var chronomancer = Pawn(PawnTypes.Chronomancer, Abilities.TurnBackTime, AbilityKind.Active, 1);
var runemage = Pawn(PawnTypes.Runemage, Abilities.RuneOfProtection, AbilityKind.Active, null, Always(7));
// The first two play the duel, so together they need every ability with an event of its own.
MatchLoadout[] allLoadouts =
[
    new([wizard, poisoner, runemage, alchemist], oracle), new([assassin, inferno, phoenix, trapper], herald),
    new([chivalry, siren, wolf, shaman], oracle), new([jester, chronomancer, snowman, berserker], herald),
];

var match = new MatchId(Guid.Parse("0198a000-0000-7000-8000-000000000001"));
MatchSeat[] allSeats =
[
    new(0, new PlayerSummary(new PlayerId(Guid.Parse("0198a000-0000-7000-8000-0000000000a0")), "Kamila"), SeatController.Player),
    new(1, new PlayerSummary(new PlayerId(Guid.Parse("0198a000-0000-7000-8000-0000000000a1")), "Bartek"), SeatController.Player),
    new(2, new PlayerSummary(new PlayerId(Guid.Parse("0198a000-0000-7000-8000-0000000000a2")), "Zofia"), SeatController.Player),
    new(3, new PlayerSummary(new PlayerId(Guid.Parse("0198a000-0000-7000-8000-0000000000a3")), "Maksymilian"), SeatController.Player),
];
Record(players: 2, matches: 20_000);
Record(players: 3, matches: 200);
Record(players: 4, matches: 200);

void Record(int players, int matches)
{
    var best = Enumerable.Range(0, matches).AsParallel()
        .Select(seed => (Seed: seed, Recording: Play(seed, players)))
        .Select(x => (x.Seed, x.Recording.Kinds, Length: x.Recording.Messages.Sum(m => m.Count),
            IsComplete: ((MatchEnded)x.Recording.Messages[0][^1]).Reason == MatchEndReason.AllPawnsHome))
        .OrderByDescending(x => x.IsComplete)
        // Rare, but the playback test looks for a pawn captured by fire and for a reborn Phoenix.
        .ThenByDescending(x => x.Kinds.Count(kind => kind is "PawnCapturedFire" or "PawnReborn"))
        .ThenByDescending(x => x.Kinds.Count).ThenBy(x => x.Length).ThenBy(x => x.Seed)
        .First();

    var folder = Path.Combine(FindRoot(), "Client", "Tests", "MatchView");
    var recording = Play(best.Seed, players);
    foreach (var seat in players == 2 ? new[] { 0, 1 } : [1])
    {
        using var file = File.Create(Path.Combine(folder, $"recorded_match{(players == 2 ? "" : $"_of_{players}")}_seat{seat}.jsonl.gz"));
        using var writer = new StreamWriter(new GZipStream(file, CompressionLevel.SmallestSize));
        foreach (var message in recording.Messages[seat])
            writer.Write(JsonSerializer.Serialize(new ServerEnvelope(message), ContractsJson.Options) + "\n");
    }
    Console.WriteLine($"Seed {best.Seed}, {best.Length} messages, {best.Kinds.Count} kinds of events: {string.Join(", ", best.Kinds.Order())}");
}

(List<ServerMessage>[] Messages, HashSet<string> Kinds) Play(int seed, int players)
{
    var (seats, loadouts) = (allSeats[..players], allLoadouts[..players]);
    var random = new Random(seed);
    var messages = seats.Select(_ => new List<ServerMessage>()).ToArray();
    var kinds = new HashSet<string>();
    var (lastEvent, lastPrompt) = (new long[seats.Length], new long[seats.Length]);

    var created = rules.CreateGame(new MatchSetup(loadouts, StartingSeat: seed % players));
    var state = created.State;
    foreach (var seat in Enumerable.Range(0, seats.Length))
    {
        lastEvent[seat] = Visible(created.Events, seat).Count;
        messages[seat].Add(new MatchSnapshot(match, seats, rules.GetView(state, seat), lastEvent[seat], TurnMs, Prompt(seat)));
    }

    while (state.Phase != TurnPhase.Finished)
    {
        var action = rules.GetLegalActions(state).MaxBy(a => Weight(a) + random.NextDouble() * 2)!.Action;
        var dice = action is RollDice or RerollDice ? random.Next(1, 7) : (int?)null;
        var outcome = rules.Apply(state, state.ActiveSeat, action, dice, random.Next).Value
            ?? throw new InvalidOperationException($"A legal action was rejected: {action}");
        state = outcome.State;
        foreach (var emitted in outcome.Events)
            kinds.Add(emitted.Event.GetType().Name + (emitted.Event is PawnCaptured captured ? captured.Cause : ""));

        foreach (var seat in Enumerable.Range(0, seats.Length))
        {
            var events = Visible(outcome.Events, seat);
            if (events.Count == 0) continue;
            messages[seat].Add(new MatchUpdate(match, lastEvent[seat] + 1, events, rules.GetView(state, seat),
                TurnMs - random.Next(TurnMs / 2), Prompt(seat)));
            lastEvent[seat] += events.Count;
        }
    }

    foreach (var list in messages) list.Add(new MatchEnded(match, state.Places, state.FinishedSeats.Count == players - 1 ? MatchEndReason.AllPawnsHome : MatchEndReason.RoundLimit));
    return (messages, kinds);

    ActionPrompt? Prompt(int seat) => state.Phase != TurnPhase.Finished && state.ActiveSeat == seat
        ? new ActionPrompt(++lastPrompt[seat], rules.GetLegalActions(state))
        : null;
}

// Sensible enough to finish a match and to use every ability.
static double Weight(LegalAction action) => action.Action switch
{
    MovePawn => 3 + 5 * action.Captures.Count + (action.Destination?.Zone == PawnZone.Home ? 6 : 0),
    CurePawn => 6,
    RollDice => 3,
    UseAbility => 1.5,
    RerollDice => 0.3,
    _ => 1,
};

static List<GameEvent> Visible(IReadOnlyList<EmittedEvent> events, int seat) =>
    [.. events.Where(e => e.OnlyVisibleToSeat is null || e.OnlyVisibleToSeat == seat).Select(e => e.Event)];

static PawnDefinition Pawn(PawnTypeId pawn, AbilityId ability, AbilityKind kind, int? uses, Dictionary<int, int>? cooldown = null) => new(pawn, $"pawn.{pawn}.name",
    new AbilityDefinition(ability, $"ability.{ability}.name", $"ability.{ability}.description", kind, uses, cooldown));

// The same cooldown for every number of players.
static Dictionary<int, int> Always(int turns) => new() { [2] = turns, [3] = turns, [4] = turns };

static string FindRoot()
{
    var directory = AppContext.BaseDirectory;
    while (!File.Exists(Path.Combine(directory, "Runepawn.slnx")))
        directory = Path.GetDirectoryName(directory) ?? throw new DirectoryNotFoundException("Runepawn.slnx");
    return directory;
}

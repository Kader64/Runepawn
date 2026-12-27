using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Contracts.Tests;

/// <summary>A sample of every message. The completeness test detects missing types.</summary>
internal static class Samples
{
    private static readonly PlayerId Player = new(Guid.Parse("0198a000-0000-7000-8000-000000000001"));
    private static readonly PlayerId Opponent = new(Guid.Parse("0198a000-0000-7000-8000-000000000002"));
    private static readonly MatchId Match = new(Guid.Parse("0198a000-0000-7000-8000-000000000003"));
    private static readonly DateTimeOffset Time = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
    private static readonly PawnRef Mine = new(0, 1);
    private static readonly PawnRef Theirs = new(1, 3);
    private static readonly PawnLocation Tile = new(PawnZone.Track, 17);
    private static readonly PawnLocation Home = new(PawnZone.Home, 2);
    private static readonly Error SomeError = new(ErrorCode.IllegalAction, "opis");

    private static readonly PawnSetId Mages = new("mages");
    private static readonly Wallet Wallet = new(1250, 40);
    private static readonly PlayerLevel Level = new(3, 120, 300);

    private static readonly PlayerLoadout Loadout = new(
        [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Trapper, PawnTypes.Assassin], Commanders.Oracle);

    private static readonly PawnDefinition Wizard = new(PawnTypes.Wizard, "pawn.wizard.name",
        new AbilityDefinition(Abilities.Teleport, "ability.teleport.name", "ability.teleport.description", AbilityKind.ActiveTurn, 2, new Dictionary<int, int> { [2] = 3, [3] = 2, [4] = 1 }));

    private static readonly PawnDefinition Wolf = new(PawnTypes.Wolf, "pawn.wolf.name",
        new AbilityDefinition(Abilities.Scent, "ability.scent.name", "ability.scent.description", AbilityKind.Passive, null));

    private static readonly CommanderDefinition Oracle = new(Commanders.Oracle, "commander.oracle.name", "commander.oracle.description", 1, 4);

    private static readonly SeatState[] Seats =
    [
        new(0, Commanders.Oracle, 1,
        [
            new PawnState(Mine, PawnTypes.Wizard, Tile, 17, 2, true, [new StatusEffect(StatusEffects.Poison, 6, Theirs) { FromNextTurn = true }], 2, 3, 1, 2) { MaxStacks = 3, StepsBeforeMove = 12 },
            new PawnState(new PawnRef(0, 0), PawnTypes.Wolf, new PawnLocation(PawnZone.StartBase, 0), null, null, false, []),
        ], 4, 2) { WaitingEffects = [StatusEffects.Speed, StatusEffects.Shield], TurnsToSureSix = 2 },
        new(1, Commanders.Oracle, null, []),
    ];

    private static readonly TrapState[] Traps = [new(Mine, 12)];


    private static readonly FireState[] Fires = [new(Mine, 16, 2)];

    private static readonly GameView View = new(0, 0, 9, TurnPhase.ChooseMove, 6, Seats, Traps, [1], Mine) { Fires = Fires, Round = 5, LastRound = 60 };

    public static IReadOnlyList<GameAction> Actions { get; } =
    [
        new RollDice(), new RerollDice(), new MovePawn(Mine), new CurePawn(Mine), new UseCommander(Mine, Theirs),
        new UseAbility(Mine, Theirs), new UseAbility(Mine, null), new EndTurn(),
    ];

    private static readonly ActionPrompt Prompt = new(5, [.. Actions.Select(a => new LegalAction(a, Home, [Theirs])), new(new RollDice(), null, [])]);

    public static IReadOnlyList<GameEvent> Events { get; } =
    [
        new GameStarted(1), new TurnStarted(1, 2, 1), new TurnEnded(1), new DiceRolled(1, 6, true), new DiceRolled(0, 6, false, true), new ExtraRollGranted(1), new ExtraRollGranted(0, Mine), new StacksChanged(Mine, 2),
        new PawnLeftBase(Mine, Tile), new PawnMoved(Mine, Tile, Home, 5, 1), new PawnTeleported(Mine, Tile, Home),
        new PawnsSwapped(Mine, Tile, new PawnRef(0, 2), Home), new PawnCaptured(Theirs, Tile, Mine, CaptureCause.Trap),
        new PawnReachedHome(Mine), new AbilityUsed(Mine, Abilities.ToxicShot, Theirs), new AbilityUsed(Mine, Abilities.PlaceTrap, null),
        new AbilityBlocked(Theirs, Abilities.ToxicShot, Mine), new CommanderUsed(1, Commanders.Oracle), new CommanderUsed(0, Commanders.Oracle, Mine, Theirs),
        new EffectApplied(Theirs, new StatusEffect(StatusEffects.Poison, 6, Mine)), new EffectTicked(Theirs, StatusEffects.Poison, 5),
        new EffectApplied(Mine, new StatusEffect(StatusEffects.ExtraRoll, null, Mine)),
        new EffectRemoved(Theirs, StatusEffects.Poison, EffectRemovalReason.Cured), new TrapPlaced(Mine, 17),
        new CaptureBlocked(Mine, Theirs, CaptureCause.Poison), new PawnReborn(Mine, Tile),
        new WaitingEffectAdded(0, StatusEffects.Speed, Mine), new WaitingEffectUsed(0, StatusEffects.Speed, Mine),
        new TrapTriggered(Mine, 17, Theirs), new TrapRemoved(Mine, 17),
        new FirePlaced(Mine, 16), new FireRemoved(Mine, 16), new PlayerFinished(1, 2),
    ];

    public static IReadOnlyList<ServerMessage> ServerMessages { get; } =
    [
        new SearchStarted(GameMode.Duel1v1), new SearchProgress([new PlayerSummary(Player, "Gość 1")], 4),
        new SearchProgress([new PlayerSummary(Player, "Gość 1"), new PlayerSummary(Opponent, "Gość 2")], 4, [Player], 20_000), new SearchCancelled(), new SearchFailed(SomeError), new MatchReady(Match),
        new RoomChanged(new Room("K7MPXQ", Player,
            [new(new PlayerSummary(Player, "Gość 1"), RoomMemberState.Ready), new(new PlayerSummary(Opponent, "Gość 2"), RoomMemberState.Away)], 1, false)),
        new RoomChanged(null, RoomExit.Removed), new RoomChanged(null),
        new MatchSnapshot(Match,
            [new MatchSeat(0, new PlayerSummary(Player, "Gość 1"), SeatController.Player), new MatchSeat(1, new PlayerSummary(Opponent, "Gość 2"), SeatController.Bot, true)],
            View, 41, 20_000, Prompt, GameMode.Friends),
        new MatchUpdate(Match, 42, Events, View, 18_500, null),
        new InactivityWarning(Match, 30_000), new SeatControlChanged(Match, 1, SeatController.Bot, 120_000),
        new MatchEnded(Match, [1, 0], MatchEndReason.AllPawnsHome), new MatchEnded(Match, [], MatchEndReason.Aborted),
        new MatchEnded(Match, [0, 1], MatchEndReason.PlayersLeft), new MatchEnded(Match, [1, 0], MatchEndReason.RoundLimit),
        new MatchRewarded(Match, [new(RewardReason.Match, 80, 0), new(RewardReason.FirstWin, 100, 0), new(RewardReason.LevelUp, 100, 10)], 100, Wallet, Level),
    ];

    public static IReadOnlyList<Message> Messages { get; } =
    [
        new ErrorResponse(SomeError), new HubReply(SomeError), new HubReply(new Error(ErrorCode.SearchBlocked, null, 90_000)), new HubReply((Error?)null),
        new GuestLoginRequest(Guid.Parse("0198a000-0000-7000-8000-000000000004"), "sekret"),
        new RefreshTokenRequest("odswiezanie"), new LogoutRequest("odswiezanie"),
        new AuthResponse(Player, "Gość 1", "dostep", Time, "odswiezanie"),
        new ProfileResponse("Żółw 7", Time, 86_400_000), new ChangeNameRequest("Żółw 7"),
        new StatisticsResponse(
            [new(GameMode.Duel1v1, 5, 3, 1, 2, []), new(GameMode.FourPlayers, 4, 1, 0, 1, [1, 2, 0, 1])], new(12, 9, 14),
            new(PawnTypes.Wolf, 9, 44), new(PawnTypes.Wizard, 10, 60), new(Commanders.Oracle, 9),
            [new(GameMode.BotMatch, 2, 1, 600, Time, 25), new(GameMode.FourPlayers, 0, null, 1500, Time, null)]),
        new StatisticsResponse([], new(0, 0, 0), null, null, null, []),
        new CatalogResponse([Wizard, Wolf], [Oracle], [new(Mages, "set.mages.name", "#3f86f5", [PawnTypes.Wizard], ["pawn.runemage.name"])]), new CollectionResponse(PawnTypes.Mvp, Commanders.Mvp),
        new LoadoutResponse(Loadout, 2, [Loadout, Loadout]), new SaveLoadoutRequest(Loadout, 2), new SaveLoadoutRequest(Loadout),
        new WalletResponse(Wallet, Level),
        new ShopResponse(
            Wallet, Level, [new(PawnTypes.Jester, new(400, 50), 500), new(PawnTypes.Siren, new(1000, 100))], [new(Commanders.Herald, new(1000, 100))],
            [new(Mages, [PawnTypes.Alchemist, PawnTypes.Wizard], 160, 200)], [PawnTypes.Jester], 30, 3_600_000),
        new ShopResponse(Wallet, Level, [], [], [], [], null, 0),
        new BuyPawnRequest(PawnTypes.Jester, Currency.Crowns, 400), new BuyCommanderRequest(Commanders.Herald, Currency.Runes, 100),
        new BuySetRequest(Mages, 160), new TakeGiftRequest(),
        new JoinQueueRequest(GameMode.Duel1v1), new JoinQueueRequest(GameMode.BotMatch, 3), new LeaveQueueRequest(), new StartNowRequest(),
        new CreateRoomRequest(), new JoinRoomRequest("K7MPXQ"), new LeaveRoomRequest(), new SetReadyRequest(true), new SetRoomBotsRequest(2),
        new RemoveFromRoomRequest(Opponent), new StartRoomRequest(),
        new JoinMatchRequest(Match), new ConfirmPresenceRequest(Match), new LeaveMatchRequest(Match),
        new LeavePenaltyResponse(90_000, 600_000),
        new ActiveMatchResponse(Match), new ActiveMatchResponse((MatchId?)null),
        .. Actions.Select((a, i) => new SubmitActionRequest(Match, i + 1, a)),
        .. ServerMessages.Select(m => new ServerEnvelope(m)),
    ];

    /// <summary>Not messages, but GameSession may persist them to be able to replay a match.</summary>
    public static IReadOnlyList<object> Persisted { get; } =
    [
        new GameState(0, 9, TurnPhase.ChooseMove, 6, true, Seats, Traps, [1], Mine) { Fires = Fires, StartingSeat = 1, Round = 5, Places = [1, 0] },
        new MatchSetup([new MatchLoadout([Wizard, Wolf], Oracle)], 0),
    ];
}

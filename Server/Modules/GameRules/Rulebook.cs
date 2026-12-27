using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.Abilities;
using Runepawn.Server.GameRules.Abilities.Active;
using Runepawn.Server.GameRules.Abilities.Passive;
using Runepawn.Server.GameRules.BoardObjects;
using Runepawn.Server.GameRules.Statuses;

namespace Runepawn.Server.GameRules;

using AbilityIds = Contracts.Common.Abilities;
using CommanderIds = Contracts.Common.Commanders;

/// <summary>
/// What every pawn, commander, status and thing on the board does, put together from reusable parts. A new pawn whose parts exist needs only an entry
/// here and in <c>Shared/Balance/characters.json</c>.
/// </summary>
internal sealed record Rulebook(
    IReadOnlyDictionary<PawnTypeId, Ability> Abilities,
    IReadOnlyDictionary<CommanderId, Commander> Commanders,
    IReadOnlyDictionary<StatusEffectId, Status> Statuses,
    IReadOnlyDictionary<StatusEffectId, WaitingEffect> WaitingEffects,
    IReadOnlyList<BoardObject> Objects,
    RulesEntry Rules)
{
    /// <summary>Turns without an exit after which a player with no pawn on the board gets a 6.</summary>
    public int SureSixAfter(CommanderId commander) => Commanders[commander].SureSixAfterTurns ?? Rules.SureSixAfterTurns;

    public static Rulebook Create(GameBalance balance)
    {
        var waiting = new Dictionary<StatusEffectId, WaitingEffect>
        {
            [StatusEffects.Speed] = new WorksDuringMove(StatusEffects.Speed),
            [StatusEffects.Shield] = new ShieldMovedPawn(balance.Of(AbilityIds.Brew).Value("shieldTurns")),
            [StatusEffects.Renewal] = new RenewAbility(),
        };
        var trap = new Trap();
        var fire = new Fire(AbilityIds.EternalFlame, balance.Of(AbilityIds.EternalFlame).ByPlayers("fireTurns"));
        var abilities = new Dictionary<PawnTypeId, Ability>
        {
            [PawnTypes.Wolf] = WorkingAlone(AbilityIds.Scent,
                new ExtraSteps(balance.Of(AbilityIds.Scent).Value("bonusSteps"), Conditions.SeesEnemy)),
            [PawnTypes.Jester] = WorkingAlone(AbilityIds.FoolsImmunity, new CannotCapture(), new ImmuneToNegativeEffects()),
            [PawnTypes.Wizard] = Active(AbilityIds.Teleport, Targets.AlliesOnTrack, new SwapPlaces()),
            [PawnTypes.Poisoner] = Active(AbilityIds.ToxicShot, Targets.EnemiesOnTrack,
                new ApplyStatus(StatusEffects.Poison, balance.Of(AbilityIds.ToxicShot).Value("poisonTurns"))),
            [PawnTypes.Trapper] = Active(AbilityIds.PlaceTrap, Targets.None, new LeaveOnTile(trap)),
            [PawnTypes.Assassin] = Active(AbilityIds.Backstab, Targets.EnemiesOnTrack,
                new JumpBehind(balance.Of(AbilityIds.Backstab).Value("sightRange"), balance.Of(AbilityIds.Backstab).Value("slowMoves"))),
            [PawnTypes.Inferno] = WorkingAlone(AbilityIds.EternalFlame, new LeaveBehind(fire)),
            [PawnTypes.SoulCollector] = WorkingAlone(AbilityIds.SoulHarvest, new CollectSouls(balance.Of(AbilityIds.SoulHarvest).ByPlayers("souls"))),
            [PawnTypes.Chivalry] = Active(AbilityIds.Charge, Targets.None,
                new ChargeForward(balance.Of(AbilityIds.Charge).Value("stunTurns"))),
            [PawnTypes.Famine] = WorkingAlone(AbilityIds.Starvation,
                new CaptureOnReachingHome(AbilityIds.Starvation, balance.Of(AbilityIds.Starvation).Amount("captures"))),
            [PawnTypes.Siren] = WorkingAlone(AbilityIds.CallOfTheSea, new PullEnemies(AbilityIds.CallOfTheSea,
                balance.Of(AbilityIds.CallOfTheSea).Value("range"), balance.Of(AbilityIds.CallOfTheSea).Value("pullSteps"),
                balance.Of(AbilityIds.CallOfTheSea).Value("slowMoves"))),
            [PawnTypes.Berserker] = Active(AbilityIds.Rage, Targets.None,
                new ApplyStatusesToSelf(
                    (StatusEffects.ExtraRoll, balance.Of(AbilityIds.Rage).Value("extraRolls")),
                    (StatusEffects.Bleeding, balance.Of(AbilityIds.Rage).Value("bleedingTurns")))) with
            {
                // The turn in which the bleeding starts counts, so after the roll one of the turns with an extra roll would be lost.
                IsOnlyBeforeRoll = true,
            },
            [PawnTypes.Snowman] = Active(AbilityIds.Snowball, Targets.EnemiesOnTrack,
                new ApplyStatus(StatusEffects.Stunned, balance.Of(AbilityIds.Snowball).Value("stunTurns"))),
            [PawnTypes.Phoenix] = WorkingAlone(AbilityIds.Rebirth, new RiseAgain(
                balance.Of(AbilityIds.Rebirth).Value("chance"), balance.Of(AbilityIds.Rebirth).Value("chancePerStack"))),
            [PawnTypes.Alchemist] = Active(AbilityIds.Brew, Targets.None, new DrawWaitingEffect([.. waiting.Keys])),
            [PawnTypes.Shaman] = WorkingAlone(AbilityIds.AncestralSpirits, new SpeedAfterLoss(AbilityIds.AncestralSpirits)),
            [PawnTypes.Chronomancer] = Active(AbilityIds.TurnBackTime, Targets.EnemiesOnTrack, new TurnBackMove()),
            [PawnTypes.Runemage] = Active(AbilityIds.RuneOfProtection, Targets.OwnOnTrack,
                new ShieldAlly(balance.Of(AbilityIds.RuneOfProtection).Value("shieldTurns"))),
            [PawnTypes.Cannoneer] = Active(AbilityIds.Cannonball, Targets.EnemiesOnTrack, new FireCannon(
                balance.Of(AbilityIds.Cannonball).Value("sightRange"), balance.Of(AbilityIds.Cannonball).Value("pushSteps"),
                balance.Of(AbilityIds.Cannonball).Value("stunTurns"))),
            [PawnTypes.Boatswain] = Active(AbilityIds.GrapplingHook, Targets.EnemiesOnTrack,
                new PullPast(balance.Of(AbilityIds.GrapplingHook).Value("range"))),
            [PawnTypes.Captain] = Active(AbilityIds.ForwardOrder, Targets.OwnOnTrack,
                new SpeedUpAlly(balance.Of(AbilityIds.ForwardOrder).Value("speedPower"), balance.Of(AbilityIds.ForwardOrder).Value("speedMoves"))),
        };
        var commanders = new Dictionary<CommanderId, Commander>
        {
            [CommanderIds.Oracle] = new(CommanderIds.Oracle) { CanReroll = true },
            [CommanderIds.Herald] = new(CommanderIds.Herald) { SureSixAfterTurns = balance.Of(CommanderIds.Herald).Value("sureSixAfterTurns") },
        };
        var statuses = new Dictionary<StatusEffectId, Status>
        {
            [StatusEffects.Poison] = new CapturesAtEnd(CaptureCause.Poison, isCuredBySix: true),
            [StatusEffects.Stunned] = new Stunned(),
            [StatusEffects.Shield] = new Shield(),
            [StatusEffects.Bleeding] = new CapturesAtEnd(CaptureCause.Bleeding, isCuredBySix: false),
            [StatusEffects.ExtraRoll] = new ExtraRoll(),
            [StatusEffects.Speed] = new ChangedMove(balance.Effects.SpeedSteps),
            [StatusEffects.Slowed] = new ChangedMove(-balance.Effects.SlowSteps),
        };
        return new Rulebook(abilities, commanders, statuses, waiting, [trap, fire], balance.Rules);

        Ability WorkingAlone(AbilityId id, params IReadOnlyList<PassivePart> parts) => new(id, balance.Of(id).Kind, null, parts);
        Ability Active(AbilityId id, Targeting targets, ActiveEffect effect, params IReadOnlyList<PassivePart> parts) =>
            new(id, balance.Of(id).Kind, new ActivePart(targets, effect), parts);
    }
}

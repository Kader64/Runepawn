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
    IReadOnlyList<BoardObject> Objects)
{
    public static Rulebook Create(GameBalance balance)
    {
        var fireRadius = balance.Of(AbilityIds.EternalFlame).Value("radius");
        var abilities = new Dictionary<PawnTypeId, Ability>
        {
            [PawnTypes.Wolf] = Passive(AbilityIds.Scent,
                new ExtraSteps(balance.Of(AbilityIds.Scent).Value("bonusSteps"), Conditions.SeesEnemy)),
            [PawnTypes.Jester] = Passive(AbilityIds.FoolsImmunity, new CannotCapture(), new ImmuneToNegativeEffects()),
            [PawnTypes.Wizard] = Active(AbilityIds.Teleport, Targets.AlliesOnTrack, new SwapPlaces()),
            [PawnTypes.Poisoner] = Active(AbilityIds.ToxicShot, Targets.EnemiesOnTrack,
                new ApplyStatus(StatusEffects.Poison, balance.Of(AbilityIds.ToxicShot).Value("poisonTurns"))),
            [PawnTypes.Trapper] = Active(AbilityIds.PlaceTrap, Targets.None, new LayTrap()),
            [PawnTypes.Assassin] = Active(AbilityIds.Backstab, Targets.EnemiesOnTrack,
                new JumpBehind(balance.Of(AbilityIds.Backstab).Value("sightRange"))),
            [PawnTypes.Inferno] = Passive(AbilityIds.EternalFlame,
                new FireArea(fireRadius, balance.Of(AbilityIds.EternalFlame).Value("burningTurns"))),
            [PawnTypes.SoulCollector] = Passive(AbilityIds.SoulHarvest, new CollectSouls(new Dictionary<int, int>
            {
                [2] = balance.Of(AbilityIds.SoulHarvest).Value("soulsFor2Players"),
                [3] = balance.Of(AbilityIds.SoulHarvest).Value("soulsFor3Players"),
                [4] = balance.Of(AbilityIds.SoulHarvest).Value("soulsFor4Players"),
            })),
            [PawnTypes.Chivalry] = Active(AbilityIds.Charge, Targets.None,
                new ChargeForward(balance.Of(AbilityIds.Charge).Value("stunTurns"))),
            [PawnTypes.Famine] = Passive(AbilityIds.Starvation,
                new CaptureOnReachingHome(AbilityIds.Starvation, balance.Of(AbilityIds.Starvation).Amount("captures"))),
            [PawnTypes.Siren] = Passive(AbilityIds.CallOfTheSea, new PullEnemies(AbilityIds.CallOfTheSea,
                balance.Of(AbilityIds.CallOfTheSea).Value("range"), balance.Of(AbilityIds.CallOfTheSea).Value("pullSteps"))),
        };
        var commanders = new Dictionary<CommanderId, Commander>
        {
            [CommanderIds.Oracle] = new(CommanderIds.Oracle) { CanReroll = true },
        };
        var statuses = new Dictionary<StatusEffectId, Status>
        {
            [StatusEffects.Poison] = new Poison(),
            [StatusEffects.Burning] = new Burning(fireRadius),
            [StatusEffects.Stunned] = new Stunned(),
        };
        return new Rulebook(abilities, commanders, statuses, [new Trap()]);

        Ability Passive(AbilityId id, params IReadOnlyList<PassivePart> parts) => new(id, balance.Of(id).Kind, null, parts);
        Ability Active(AbilityId id, Targeting targets, ActiveEffect effect, params IReadOnlyList<PassivePart> parts) =>
            new(id, balance.Of(id).Kind, new ActivePart(targets, effect), parts);
    }
}

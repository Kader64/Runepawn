using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.Abilities;
using Runepawn.Server.GameRules.Abilities.Active;
using Runepawn.Server.GameRules.Abilities.Passive;
using Runepawn.Server.GameRules.Statuses;

namespace Runepawn.Server.GameRules;

using AbilityIds = Contracts.Common.Abilities;
using CommanderIds = Contracts.Common.Commanders;

/// <summary>
/// What every pawn, commander and status does, put together from reusable parts. A new pawn whose parts exist needs only an entry
/// here and in <c>Shared/Balance/characters.json</c>.
/// </summary>
internal sealed record Rulebook(
    IReadOnlyDictionary<PawnTypeId, Ability> Abilities,
    IReadOnlyDictionary<CommanderId, Commander> Commanders,
    IReadOnlyDictionary<StatusEffectId, Status> Statuses)
{
    public static Rulebook Create(GameBalance balance)
    {
        var abilities = new Dictionary<PawnTypeId, Ability>
        {
            [PawnTypes.Wolf] = Passive(AbilityIds.Scent,
                new ExtraSteps(balance.Value(AbilityIds.Scent, "bonusSteps"), Conditions.SeesEnemy)),
            [PawnTypes.Jester] = Passive(AbilityIds.FoolsImmunity, new CannotCapture(), new ImmuneToNegativeEffects()),
            [PawnTypes.Wizard] = Active(AbilityIds.Teleport, Targets.AlliesOnTrack, new SwapPlaces()),
            [PawnTypes.Poisoner] = Active(AbilityIds.ToxicShot, Targets.EnemiesOnTrack,
                new ApplyStatus(StatusEffects.Poison, balance.Value(AbilityIds.ToxicShot, "poisonTurns"))),
            [PawnTypes.Trapper] = Active(AbilityIds.PlaceTrap, Targets.None, new LayTrap()),
            [PawnTypes.Assassin] = Active(AbilityIds.Backstab, Targets.EnemiesOnTrack,
                new JumpBehind(balance.Value(AbilityIds.Backstab, "sightRange"))),
        };
        var commanders = new Dictionary<CommanderId, Commander>
        {
            [CommanderIds.Oracle] = new(CommanderIds.Oracle, CanReroll: true, []),
        };
        var statuses = new Dictionary<StatusEffectId, Status>
        {
            [StatusEffects.Poison] = new Poison(),
        };
        return new Rulebook(abilities, commanders, statuses);

        Ability Passive(AbilityId id, params IReadOnlyList<PassivePart> parts) => new(id, balance.KindOf(id), null, parts);
        Ability Active(AbilityId id, Targeting targets, ActiveEffect effect) =>
            new(id, balance.KindOf(id), new ActivePart(targets, effect), []);
    }
}

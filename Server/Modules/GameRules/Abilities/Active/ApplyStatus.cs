using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Puts a harmful status on the target. A pawn that already has it cannot be aimed at.</summary>
internal sealed class ApplyStatus(StatusEffectId status, int turns) : ActiveEffect
{
    public override bool IsNegative => true;

    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        target!.Effects.All(effect => effect.Id != status);

    public override void Apply(Play play, PawnState user, PawnState? target) =>
        play.AddEffect(target!.Pawn, new StatusEffect(status, turns, user.Pawn));
}

/// <summary>Puts a status on the pawn itself. It cannot be used again while the status lasts.</summary>
/// <param name="turns">Turns of the owner, counting the current one.</param>
internal sealed class ApplyStatusToSelf(StatusEffectId status, int turns) : ActiveEffect
{
    public override bool CanApply(Play play, PawnState user, PawnState? target) => user.Effects.All(effect => effect.Id != status);

    public override void Apply(Play play, PawnState user, PawnState? target) =>
        play.AddEffect(user.Pawn, new StatusEffect(status, turns, user.Pawn));
}

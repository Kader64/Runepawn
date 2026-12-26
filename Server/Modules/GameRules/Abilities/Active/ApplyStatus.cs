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

/// <summary>Puts statuses on the pawn itself. It cannot be used while the pawn has one of them.</summary>
/// <param name="statuses">Each with its turns of the owner, counting the current one, or its moves.</param>
internal sealed class ApplyStatusesToSelf(params (StatusEffectId Id, int Turns)[] statuses) : ActiveEffect
{
    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        user.Effects.All(effect => statuses.All(status => status.Id != effect.Id));

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        foreach (var (id, turns) in statuses) play.AddEffect(user.Pawn, new StatusEffect(id, turns, user.Pawn));
    }
}

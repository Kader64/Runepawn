using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Gives speed to the target and ends the cooldown of its ability. A pawn that would gain neither cannot be aimed at.</summary>
/// <param name="power">See <see cref="StatusEffect.Power"/>.</param>
/// <param name="moves">Next moves of the target that are longer.</param>
internal sealed class SpeedUpAlly(int power, int moves) : ActiveEffect
{
    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        target!.AbilityCooldownLeft > 0 || play.IsStrongerThanNow(target.Pawn, SpeedFrom(user));

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        play.AddEffect(target!.Pawn, SpeedFrom(user));
        play.EndCooldown(target.Pawn);
    }

    private StatusEffect SpeedFrom(PawnState user) => new(StatusEffects.Speed, moves, user.Pawn) { Power = power };
}

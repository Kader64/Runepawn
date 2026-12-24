using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Draws one of the effects, each with the same chance. It waits for the next pawn that the player moves.</summary>
internal sealed class DrawWaitingEffect(IReadOnlyList<StatusEffectId> effects) : ActiveEffect
{
    public override void Apply(Play play, PawnState user, PawnState? target) =>
        play.AddWaitingEffect(effects[play.Draw(effects.Count)], user.Pawn);
}

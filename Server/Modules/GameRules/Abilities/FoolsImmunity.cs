using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>Jester: poison and traps do not affect it, but it cannot capture, so an enemy blocks its move. It can be captured normally.</summary>
internal sealed class FoolsImmunity : Ability
{
    public override AbilityId Id => Contracts.Common.Abilities.FoolsImmunity;
    public override AbilityKind Kind => AbilityKind.Passive;
    public override bool CanCapture => false;
    public override bool IsImmuneToNegativeEffects => true;
}

using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>One way to use an ability now.</summary>
/// <param name="Destination">Where the pawn using the ability will stand, <c>null</c> when it does not move.</param>
internal sealed record AbilityOption(PawnRef? Target, PawnLocation? Destination);

/// <summary>
/// Rules of one ability. Passive abilities override the properties, the others <see cref="GetOptions"/> and <see cref="Use"/>.
/// The engine checks the uses left, the turn phase and whether the pawn has just left its base.
/// </summary>
internal abstract class Ability
{
    public abstract AbilityId Id { get; }
    public abstract AbilityKind Kind { get; }

    /// <summary>Hides from the opponent that the ability was used and how many uses are left.</summary>
    public virtual bool IsHidden => false;

    public virtual bool CanCapture => true;
    public virtual bool IsImmuneToNegativeEffects => false;

    /// <summary>Tiles added to a dice move that starts on the track.</summary>
    public virtual int BonusSteps(Play play, PawnState pawn) => 0;

    /// <summary>Must not depend on the opponent's hidden traps, because the player sees the result.</summary>
    /// <param name="pawn">Stands on the track or the home lane.</param>
    public virtual IEnumerable<AbilityOption> GetOptions(Play play, PawnState pawn) => [];

    /// <param name="target">Comes from one of <see cref="GetOptions"/>.</param>
    public virtual void Use(Play play, PawnState pawn, PawnRef? target) =>
        throw new InvalidOperationException($"Ability {Id} cannot be activated.");
}

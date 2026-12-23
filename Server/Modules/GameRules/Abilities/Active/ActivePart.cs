using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>One way to use an ability now.</summary>
/// <param name="Destination">Where the pawn using the ability will stand, <c>null</c> when it does not move.</param>
/// <param name="Captures">Enemies that will be captured at once.</param>
internal sealed record AbilityOption(PawnRef? Target, PawnLocation? Destination, IReadOnlyList<PawnRef> Captures);

/// <summary>
/// Whom the ability can be aimed at and what it does. The engine checks the limits, the turn phase and whether the pawn has just
/// left its base.
/// </summary>
internal sealed record ActivePart(Targeting Targets, ActiveEffect Effect)
{
    /// <param name="user">Stands on the track or the home lane.</param>
    public IEnumerable<AbilityOption> GetOptions(Play play, PawnState user) =>
        from target in Targets(play, user)
        where !(Effect.IsNegative && target is not null && play.IsImmune(target)) && Effect.CanApply(play, user, target)
        select new AbilityOption(target?.Pawn, Effect.Destination(play, user, target), Effect.Captures(play, user, target));
}

/// <summary>
/// What an activated ability does. Answers other than <see cref="Apply"/> must not depend on the opponent's hidden traps,
/// because the player sees them. The target is <c>null</c> with <see cref="Abilities.Active.Targets.None"/>.
/// </summary>
internal abstract class ActiveEffect
{
    /// <inheritdoc cref="Ability.IsHidden"/>
    public virtual bool IsHidden => false;

    /// <summary>A negative effect cannot be aimed at an immune pawn.</summary>
    public virtual bool IsNegative => false;

    public virtual bool CanApply(Play play, PawnState user, PawnState? target) => true;

    /// <inheritdoc cref="AbilityOption"/>
    public virtual PawnLocation? Destination(Play play, PawnState user, PawnState? target) => null;

    /// <inheritdoc cref="AbilityOption"/>
    public virtual IReadOnlyList<PawnRef> Captures(Play play, PawnState user, PawnState? target) => [];

    public abstract void Apply(Play play, PawnState user, PawnState? target);
}

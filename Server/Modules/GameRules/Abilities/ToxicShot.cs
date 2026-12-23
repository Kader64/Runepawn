using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>Poisoner: poisons an enemy anywhere on the track. The engine counts the poison down at the end of the victim's turns.</summary>
internal sealed class ToxicShot(GameBalance balance) : Ability
{
    public override AbilityId Id => Contracts.Common.Abilities.ToxicShot;
    public override AbilityKind Kind => AbilityKind.Active;

    public override IEnumerable<AbilityOption> GetOptions(Play play, PawnState pawn) => play.Pawns
        .Where(enemy => enemy.Pawn.Seat != pawn.Pawn.Seat
            && enemy.Location.Zone == PawnZone.Track
            && !play.AbilityOf(enemy).IsImmuneToNegativeEffects
            && enemy.Effects.All(effect => effect.Id != StatusEffects.Poison))
        .Select(enemy => new AbilityOption(enemy.Pawn, null));

    public override void Use(Play play, PawnState pawn, PawnRef? target)
    {
        var victim = play.Pawn(target!.Value);
        var poison = new StatusEffect(StatusEffects.Poison, balance.PoisonTurns, pawn.Pawn);
        play.Update(victim with { Effects = [.. victim.Effects, poison] });
        play.Emit(new EffectApplied(victim.Pawn, poison));
    }
}

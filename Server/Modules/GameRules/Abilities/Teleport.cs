using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>Wizard: swaps places with an allied pawn, so both tiles stay occupied by one pawn. Both pawns can fall into a trap.</summary>
internal sealed class Teleport : Ability
{
    public override AbilityId Id => Contracts.Common.Abilities.Teleport;
    public override AbilityKind Kind => AbilityKind.ActiveTurn;

    public override IEnumerable<AbilityOption> GetOptions(Play play, PawnState pawn) =>
        pawn.Location.Zone != PawnZone.Track
            ? []
            : play.State.Seats[pawn.Pawn.Seat].Pawns
                .Where(ally => ally.Location.Zone == PawnZone.Track && ally.Pawn != pawn.Pawn)
                .Select(ally => new AbilityOption(ally.Pawn, ally.Location));

    public override void Use(Play play, PawnState pawn, PawnRef? target)
    {
        var ally = play.Pawn(target!.Value);
        var pawnTo = play.Place(pawn.Pawn, ally.Steps!.Value);
        var allyTo = play.Place(ally.Pawn, pawn.Steps!.Value);
        play.Emit(new PawnsSwapped(pawn.Pawn, pawnTo, ally.Pawn, allyTo));
        play.TriggerTrap(pawn.Pawn);
        play.TriggerTrap(ally.Pawn);
    }
}

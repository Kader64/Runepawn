using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>Assassin: when an enemy sees it, jumps to the free tile directly behind that enemy. Captures nobody.</summary>
internal sealed class Backstab(GameBalance balance) : Ability
{
    public override AbilityId Id => Contracts.Common.Abilities.Backstab;
    public override AbilityKind Kind => AbilityKind.Active;

    public override IEnumerable<AbilityOption> GetOptions(Play play, PawnState pawn)
    {
        if (pawn.Location.Zone != PawnZone.Track) yield break;

        foreach (var enemy in play.Pawns.Where(p => p.Pawn.Seat != pawn.Pawn.Seat && p.Location.Zone == PawnZone.Track))
            if (StepsBehind(play, pawn, enemy) is { } steps)
                yield return new AbilityOption(enemy.Pawn, Track.Locate(pawn.Pawn.Seat, steps));
    }

    public override void Use(Play play, PawnState pawn, PawnRef? target)
    {
        var steps = StepsBehind(play, pawn, play.Pawn(target!.Value))!.Value;
        var to = play.Place(pawn.Pawn, steps);
        play.Emit(new PawnTeleported(pawn.Pawn, pawn.Location, to));
        play.TriggerTrap(pawn.Pawn);
    }

    private int? StepsBehind(Play play, PawnState pawn, PawnState enemy)
    {
        if (play.LookAhead(enemy, balance.BackstabSightRange) is not { } sight || sight.Pawn.Pawn != pawn.Pawn) return null;
        if (play.PawnOnTrack(Track.Offset(enemy.Location.Index, -1)) is not null) return null;

        // The tile before the pawn's own start tile is not on its path.
        var steps = pawn.Steps!.Value - sight.Distance - 1;
        return steps >= 0 ? steps : null;
    }
}

using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Swaps the pawn with an ally, so both tiles stay occupied by one pawn. Both pawns can fall into a trap.</summary>
internal sealed class SwapPlaces : ActiveEffect
{
    public override bool CanApply(Play play, PawnState user, PawnState? target) => user.Location.Zone == PawnZone.Track;

    public override PawnLocation? Destination(Play play, PawnState user, PawnState? target) => target!.Location;

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        play.RememberTile(user.Pawn);
        play.RememberTile(target!.Pawn);
        var userTo = play.Place(user.Pawn, target.Steps!.Value);
        var targetTo = play.Place(target.Pawn, user.Steps!.Value);
        play.Emit(new PawnsSwapped(user.Pawn, userTo, target.Pawn, targetTo));
        play.EnterTile(user.Pawn);
        play.EnterTile(target.Pawn);
    }
}

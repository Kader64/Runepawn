using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>A stun turns passive abilities off, and so does home.</summary>
public sealed class StunAndHomeTests
{
    private static void Stun(Scenario game, PawnRef pawn) =>
        game.Set(game[pawn] with { Effects = [new(StatusEffects.Stunned, 1, game.Theirs(Wizard))] });

    private static void StartMyTurn(Scenario game)
    {
        game.State = game.State with { ActiveSeat = 1, Phase = TurnPhase.AfterMove };
        game.Do(new EndTurn());
    }

    [Theory]
    [InlineData(false, 31)]
    [InlineData(true, 30)]
    public void Stunned_siren_pulls_nobody(bool stunned, int tile)
    {
        var game = new Scenario([Siren]);
        var (siren, enemy) = (game.Mine(Siren), game.Theirs(Wizard));
        game.OnTrack(siren, 34).OnTrack(enemy, 30);
        if (stunned) Stun(game, siren);
        StartMyTurn(game);
        game.AssertOnTrack(enemy, tile);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Stunned_phoenix_is_not_reborn(bool stunned)
    {
        var game = new Scenario([Phoenix]) { Draws = _ => 0 };
        var (phoenix, enemy) = (game.Mine(Phoenix), game.Theirs(Wizard));
        game.OnTrack(phoenix, 32).OnTrack(enemy, 30);
        if (stunned) Stun(game, phoenix);
        game.TurnOf(1).Roll(2).Move(enemy);
        Assert.Equal(stunned ? PawnZone.StartBase : PawnZone.Track, game[phoenix].Location.Zone);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void Stunned_soul_collector_collects_nothing(bool stunned, int souls)
    {
        var game = new Scenario([SoulCollector]);
        var (collector, ally) = (game.Mine(SoulCollector), game.Mine(Wizard));
        game.OnTrack(collector, 20).OnTrack(ally, 5).OnTrack(game.Theirs(Wizard), 8);
        if (stunned) Stun(game, collector);
        game.Roll(3).Move(ally);
        Assert.Equal(souls, game[collector].Stacks);
    }

    [Theory]
    [InlineData(PawnZone.Track, false, true)]
    [InlineData(PawnZone.Track, true, false)]
    [InlineData(PawnZone.Home, false, false)]
    public void Shaman_helps_from_the_track_unless_stunned(PawnZone zone, bool stunned, bool helps)
    {
        var game = new Scenario([Shaman]);
        var (shaman, enemy) = (game.Mine(Shaman), game.Theirs(Wizard));
        game.At(shaman, zone == PawnZone.Track ? 10 : Board.HomeSteps).OnTrack(game.Mine(Wizard), 32).OnTrack(enemy, 30);
        if (stunned) Stun(game, shaman);
        game.TurnOf(1).Roll(2).Move(enemy);
        Assert.Equal(helps, game.State.Seats[0].WaitingEffects.Count > 0);
    }

    [Fact]
    public void Speed_works_when_it_would_overshoot_home()
    {
        var game = new Scenario([Shaman]);
        var (mover, enemy) = (game.Mine(Poisoner), game.Theirs(Wizard));
        game.OnTrack(game.Mine(Shaman), 10).At(mover, Board.HomeSteps - 3).OnTrack(game.Mine(Wizard), 32).OnTrack(enemy, 30);
        game.TurnOf(1).Roll(2).Move(enemy);
        if (game.State.ActiveSeat == 1) game.Do(new EndTurn());
        game.Roll(2).Move(mover);
        Assert.Equal(PawnZone.Home, game[mover].Location.Zone);
        Assert.Equal(3, game.Single<PawnMoved>().Steps);
    }
}

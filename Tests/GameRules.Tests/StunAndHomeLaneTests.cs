using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>A stun turns passive abilities off, and the home lane turns none of them off.</summary>
public sealed class StunAndHomeLaneTests
{
    /// <summary>Seat 0 starts on tile 0, so this is its last track tile.</summary>
    private const int LastTile = Places.LastTrackStep;

    private static void Stun(Scenario game, PawnRef pawn) =>
        game.Set(game[pawn] with { Effects = [new(StatusEffects.Stunned, 1, game.Theirs(Wizard))] });

    private static void StartMyTurn(Scenario game)
    {
        game.State = game.State with { ActiveSeat = 1, Phase = TurnPhase.AfterMove };
        game.Do(new EndTurn());
    }

    [Theory]
    [InlineData(false, 39)]
    [InlineData(true, 38)]
    public void Stunned_siren_pulls_nobody(bool stunned, int tile)
    {
        var game = new Scenario([Siren]);
        var (siren, enemy) = (game.Mine(Siren), game.Theirs(Wizard));
        game.OnTrack(siren, 42).OnTrack(enemy, 38);
        if (stunned) Stun(game, siren);
        StartMyTurn(game);
        game.AssertOnTrack(enemy, tile);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Stunned_inferno_burns_nobody(bool stunned)
    {
        var game = new Scenario([Inferno]);
        var enemy = game.Theirs(Wizard);
        game.OnTrack(game.Mine(Inferno), 40).OnTrack(enemy, 41).OnTrack(game.Mine(Poisoner), 5);
        game.Set(game[game.Mine(Poisoner)] with { AbilityUsesLeft = 0 });
        if (stunned) game.Set(game[game.Mine(Inferno)] with { Effects = [new(StatusEffects.Stunned, 2, enemy)] });
        game.Roll(1).Move(game.Mine(Poisoner));
        Assert.Equal(!stunned, game[enemy].Effects.Any(effect => effect.Id == StatusEffects.Burning));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Stunned_phoenix_is_not_reborn(bool stunned)
    {
        var game = new Scenario([Phoenix]) { Draws = _ => 0 };
        var (phoenix, enemy) = (game.Mine(Phoenix), game.Theirs(Wizard));
        game.OnTrack(phoenix, 40).OnTrack(enemy, 38);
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
    [InlineData(PawnZone.HomeLane, false, true)]
    public void Shaman_helps_from_the_board_unless_stunned(PawnZone zone, bool stunned, bool helps)
    {
        var game = new Scenario([Shaman]);
        var (shaman, enemy) = (game.Mine(Shaman), game.Theirs(Wizard));
        game.At(shaman, zone == PawnZone.Track ? 10 : Places.FirstLaneStep).OnTrack(game.Mine(Wizard), 40).OnTrack(enemy, 38);
        if (stunned) Stun(game, shaman);
        game.TurnOf(1).Roll(2).Move(enemy);
        Assert.Equal(helps, game.State.Seats[0].WaitingEffects.Count > 0);
    }

    [Fact]
    public void Siren_on_the_home_lane_pulls_up_to_the_last_track_tile_and_captures_nobody()
    {
        var game = new Scenario([Siren]);
        var enemy = game.Theirs(Wizard);
        game.At(game.Mine(Siren), Places.FirstLaneStep).OnTrack(enemy, LastTile - 1);
        StartMyTurn(game);
        game.AssertOnTrack(enemy, LastTile);
        StartMyTurn(game);
        game.AssertOnTrack(enemy, LastTile);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Fire_from_the_home_lane_is_shorter_the_deeper_inferno_stands(int depth, bool burns)
    {
        var game = new Scenario([Inferno]);
        var (enemy, other) = (game.Theirs(Wizard), game.Mine(Trapper));
        game.At(game.Mine(Inferno), Places.FirstLaneStep + depth).OnTrack(enemy, depth == 0 ? LastTile - 1 : LastTile).OnTrack(other, 5);
        game.Set(game[other] with { AbilityUsesLeft = 0 }).Roll(1).Move(other);
        Assert.Equal(burns, game[enemy].Effects.Any(effect => effect.Id == StatusEffects.Burning));
    }

    [Fact]
    public void Soul_collector_gets_its_extra_roll_on_the_home_lane()
    {
        var game = new Scenario([SoulCollector]);
        var collector = game.Mine(SoulCollector);
        game.At(collector, LastTile).Set(game[collector] with { Stacks = 3 }).Roll(2).Move(collector);
        Assert.Equal(PawnZone.HomeLane, game[collector].Location.Zone);
        Assert.Equal(new ExtraRollGranted(0, collector), game.Single<ExtraRollGranted>());
    }

    [Fact]
    public void Wizard_cannot_teleport_from_the_home_lane_but_the_poisoner_can_shoot()
    {
        var game = new Scenario();
        var (wizard, poisoner, enemy) = (game.Mine(Wizard), game.Mine(Poisoner), game.Theirs(Wizard));
        game.At(wizard, Places.FirstLaneStep).At(poisoner, Places.FirstLaneStep + 1).OnTrack(game.Mine(Trapper), 5).OnTrack(enemy, 30);
        Assert.DoesNotContain(game.Legal, legal => legal.Action is UseAbility use && use.Pawn == wizard);
        game.Roll(1).Move(game.Mine(Trapper));
        Assert.True(game.Can(new UseAbility(poisoner, enemy)));
    }

    [Fact]
    public void Speed_works_when_it_would_overshoot_home()
    {
        var game = new Scenario([Shaman]);
        var (mover, enemy) = (game.Mine(Poisoner), game.Theirs(Wizard));
        game.OnTrack(game.Mine(Shaman), 10).At(mover, Board.HomeSteps - 3).OnTrack(game.Mine(Wizard), 40).OnTrack(enemy, 38);
        game.TurnOf(1).Roll(2).Move(enemy);
        if (game.State.ActiveSeat == 1) game.Do(new EndTurn());
        game.Roll(2).Move(mover);
        Assert.Equal(PawnZone.Home, game[mover].Location.Zone);
        Assert.Equal(3, game.Single<PawnMoved>().Steps);
    }
}

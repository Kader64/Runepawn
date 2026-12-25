using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>What is different when more than two players sit at the board.</summary>
public sealed class FourPlayerTests
{
    private readonly Scenario _game = new(players: 4);

    [Theory]
    [InlineData(2, 1, 24)]
    [InlineData(3, 1, 12)]
    [InlineData(3, 2, 24)]
    [InlineData(4, 1, 12)]
    [InlineData(4, 2, 24)]
    [InlineData(4, 3, 36)]
    public void Everyone_leaves_the_base_on_their_own_start_tile(int players, int seat, int tile)
    {
        var game = new Scenario(players: players).TurnOf(seat);
        var pawn = game.Find(seat, Wizard);

        game.Roll(6).Move(pawn);

        game.AssertOnTrack(pawn, tile);
    }

    [Fact]
    public void Turns_go_around_the_board()
    {
        foreach (var next in new[] { 1, 2, 3, 0 })
        {
            _game.PassTurn();
            Assert.Equal(next, _game.State.ActiveSeat);
        }
    }

    [Fact]
    public void Match_goes_on_after_the_winner_who_has_no_more_turns()
    {
        PutLastPawnBeforeHome(0);
        _game.Roll(1).Move(_game.Mine(Wizard));

        Assert.Equal(new PlayerFinished(0, 1), _game.Single<PlayerFinished>());
        Assert.Equal([0], _game.State.FinishedSeats);
        Assert.Equal(1, _game.State.ActiveSeat);

        _game.PassTurn().PassTurn().PassTurn();
        Assert.Equal(1, _game.State.ActiveSeat);
    }

    [Fact]
    public void Match_ends_when_the_third_player_finishes()
    {
        foreach (var (seat, place) in new[] { (0, 1), (1, 2), (2, 3) })
        {
            Assert.NotEqual(TurnPhase.Finished, _game.State.Phase);
            Assert.Equal(seat, _game.State.ActiveSeat);
            PutLastPawnBeforeHome(seat);
            _game.Roll(1).Move(_game.Find(seat, Wizard));
            Assert.Equal(new PlayerFinished(seat, place), _game.Single<PlayerFinished>());
        }

        Assert.Equal(TurnPhase.Finished, _game.State.Phase);
        Assert.Equal([0, 1, 2], _game.State.FinishedSeats);
        Assert.Empty(_game.Legal);
    }

    [Fact]
    public void Famine_that_finishes_its_player_still_captures_when_the_match_goes_on()
    {
        var game = new Scenario([Famine], players: 4);
        foreach (var pawn in game.State.Seats[0].Pawns) game.At(pawn.Pawn, Board.HomeSteps);
        game.At(game.Mine(Famine), Board.HomeSteps - 1).At(game.Theirs(Wizard), 5).At(game.Find(2, Wizard), 9).At(game.Find(3, Wizard), 7);

        game.Roll(1).Move(game.Mine(Famine));

        game.AssertInBase(game.Find(2, Wizard));
        game.AssertInBase(game.Find(3, Wizard));
        Assert.Equal(5, game[game.Theirs(Wizard)].Steps);
    }

    [Fact]
    public void Trap_cannot_be_placed_on_any_start_tile()
    {
        var trapper = _game.Mine(Trapper);
        Assert.False(_game.OnTrack(trapper, 12).Can(new UseAbility(trapper, null)));
        Assert.False(_game.OnTrack(trapper, 36).Can(new UseAbility(trapper, null)));
        Assert.True(_game.OnTrack(trapper, 13).Can(new UseAbility(trapper, null)));
    }

    [Theory]
    [InlineData(3, 5)]
    [InlineData(4, 7)]
    public void Soul_Collector_needs_more_souls_with_more_players(int players, int souls)
    {
        Assert.Null(ExtraRollAfterCaptureWith(souls - 2));
        Assert.NotNull(ExtraRollAfterCaptureWith(souls - 1));

        ExtraRollGranted? ExtraRollAfterCaptureWith(int stacks)
        {
            var game = new Scenario([SoulCollector], players: players);
            var collector = game.Mine(SoulCollector);
            game.OnTrack(collector, 3).OnTrack(game.Theirs(Wizard), 4).Set(game[collector] with { Stacks = stacks });
            game.Roll(1).Move(collector);
            return game.Events.OfType<ExtraRollGranted>().SingleOrDefault();
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Match_needs_two_to_four_players(int players) =>
        Assert.Throws<ArgumentException>(() => new Scenario(players: players));

    private void PutLastPawnBeforeHome(int seat)
    {
        foreach (var pawn in _game.State.Seats[seat].Pawns) _game.At(pawn.Pawn, Board.HomeSteps);
        _game.At(_game.Find(seat, Wizard), Board.HomeSteps - 1);
    }
}

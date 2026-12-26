using Runepawn.Client.MatchView.Hud;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class ResultSummaryTests
{
    [Fact]
    public void Winner_with_all_pawns_home_stands_on_the_podium()
    {
        var result = Of(homes: [4, 1], places: [0, 1]);

        Assert.Equal((ResultLook.Victory, "matchview.result.won", "matchview.result.won_text", 0), (result.Look, result.TitleKey, result.Text, result.PodiumSeat));
        Assert.Equal([new ResultLine(0, 4, null, null), new ResultLine(1, 1, null, null)], result.Rows);
    }

    [Fact]
    public void Loser_of_a_duel_sees_the_winner_but_keeps_the_first_row()
    {
        var result = Of(homes: [2, 4], places: [1, 0]);

        Assert.Equal((ResultLook.Defeat, "matchview.result.lost_text P1", 1), (result.Look, result.Text, result.PodiumSeat));
        Assert.Equal([0, 1], result.Rows.Select(row => row.Seat));
    }

    [Fact]
    public void Middle_place_of_four_keeps_the_own_pawns_on_the_podium()
    {
        var result = Of(homes: [4, 4, 1, 0], places: [1, 0, 2, 3]);

        Assert.Equal((ResultLook.Place, "matchview.place.2", 0), (result.Look, result.TitleKey, result.PodiumSeat));
        Assert.Equal([(1, 1), (0, 2), (2, 3), (3, 4)], result.Rows.Select(row => (row.Seat, row.Place!.Value)));
    }

    [Fact]
    public void Last_round_adds_the_tiles_that_were_left()
    {
        var result = Of(homes: [3, 3], places: [0, 1], MatchEndReason.RoundLimit);

        Assert.Equal("matchview.result.limit_won_text", result.Text);
        Assert.All(result.Rows, row => Assert.EndsWith($" {Board.HomeSteps + 1}", row.Note));
    }

    [Fact]
    public void Player_who_was_away_reads_that_the_bot_played() =>
        Assert.Equal("matchview.result.away_text", Of(homes: [4, 0], places: [0, 1], botPlayed: true).Text);

    /// <summary>The viewer has seat 0. The pawns that are not home wait in the start base.</summary>
    private static ResultSummary Of(int[] homes, int[] places, MatchEndReason reason = MatchEndReason.AllPawnsHome, bool botPlayed = false)
    {
        var seats = homes.Select((home, seat) => new SeatState(seat, Commanders.Oracle, null,
            [.. Enumerable.Range(0, Board.PawnsPerPlayer).Select(slot => slot < home
                ? new PawnState(new(seat, slot), PawnTypes.Wolf, new(PawnZone.Home, 0), Board.HomeSteps, null, false, [])
                : new PawnState(new(seat, slot), PawnTypes.Wolf, new(PawnZone.StartBase, 0), null, null, false, []))]));
        var view = new GameView(0, 0, 1, TurnPhase.Finished, null, [.. seats], [], []);
        return ResultSummary.Of(new Keys(), view, places, reason, botPlayed, seat => $"P{seat}");
    }

    /// <summary>Gives the key and its arguments.</summary>
    private sealed class Keys : ILocalizer
    {
        public string Translate(string key, params object[] args) => string.Join(" ", args.Prepend(key));
    }
}

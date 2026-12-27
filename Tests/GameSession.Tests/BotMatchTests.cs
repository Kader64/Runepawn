using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.GameSession.Tests;

/// <summary>Matches in which some seats belong to bots from the start.</summary>
public sealed class BotMatchTests(Database database) : IClassFixture<Database>
{
    [Theory]
    [InlineData(1, new[] { "Bot" })]
    [InlineData(3, new[] { "Bot 1", "Bot 2", "Bot 3" })]
    public async Task Bots_take_the_seats_after_the_player_and_nobody_waits_for_them(int bots, string[] names)
    {
        await using var module = await StartModuleAsync();

        var match = await TestMatch.StartAsync(module, players: 1, bots);

        var seats = match.SentTo<MatchSnapshot>(match.A)[^1].Seats;
        Assert.Equal((false, SeatController.Player), (seats[0].IsBot, seats[0].Controller));
        Assert.Equal(names, seats.Skip(1).Select(seat => seat.Player.DisplayName));
        Assert.All(seats.Skip(1), seat => Assert.Equal((true, SeatController.Bot), (seat.IsBot, seat.Controller)));
        Assert.NotNull(match.PromptOf(match.A));
        Assert.All(module.Sent, sent => Assert.Equal(match.A, sent.Player));
    }

    [Fact]
    public async Task Bots_play_one_after_another_and_the_turn_comes_back()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 1, bots: 2);
        await match.PlayTurnAsync(match.A);

        // Each bot rolls, moves and ends the turn.
        for (var i = 0; i < 6; i++)
        {
            Assert.Equal(i, module.Bot.Decisions);
            match.Pass(1.5);
        }

        Assert.NotNull(match.PromptOf(match.A));
        Assert.Empty(match.SentTo<SeatControlChanged>(match.A));
    }

    [Fact]
    public async Task Bot_that_starts_waits_until_the_introduction_ends()
    {
        await using var module = await StartModuleAsync();
        module.StartingSeat = 1;
        var match = await TestMatch.StartAsync(module, players: 1, bots: 1);

        match.Pass(4);
        Assert.Equal(0, module.Bot.Decisions);
        match.Pass(1.5);
        Assert.Equal(1, module.Bot.Decisions);
    }

    [Fact]
    public async Task Bot_can_win_and_its_seat_cannot_be_taken()
    {
        await using var module = await StartModuleAsync();
        module.StartingSeat = 1;
        var match = await TestMatch.StartAsync(module, players: 1, bots: 1);
        var bot = match.SentTo<MatchSnapshot>(match.A)[^1].Seats[1].Player.Player;
        Assert.Equal(ErrorCode.NotMatchParticipant, await match.JoinAsync(bot));
        foreach (var roll in new[] { 6, 6, 6, 2 }) module.Dice.Enqueue(roll);

        match.Pass(4);
        for (var i = 0; i < 8; i++) match.Pass(1.5);

        Assert.Equal([1, 0], Assert.IsType<MatchEnded>(match.SentTo(match.A)[^1]).Places);
        var completed = await module.WaitForAsync<MatchCompleted>();
        Assert.Null(completed.Winner);
        Assert.Equal([match.A], completed.Players);
        Assert.Equal([null, match.A], completed.Places);
        Assert.Empty(completed.Forfeited);
        Assert.Empty(module.Published.OfType<PlayerLeftMatch>());
    }

    [Fact]
    public async Task Match_goes_on_after_the_first_player_finishes_and_they_can_leave_early()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3, bots: 1);
        foreach (var roll in new[] { 6, 6, 6, 2 }) module.Dice.Enqueue(roll);
        for (var i = 0; i < 4; i++) await match.ActAsync(match.A, new RollDice(), new MovePawn(new PawnRef(0, 0)));
        Assert.Empty(match.SentTo<MatchEnded>(match.A));

        // A has no more turns, so they are never warned about being away.
        for (var turn = 0; turn < 5; turn++)
        {
            await match.PlayTurnAsync(match.B);
            await match.ActAsync(match.C, new RollDice(), new MovePawn(new PawnRef(2, 0)), new EndTurn());
            for (var i = 0; i < 3; i++) match.Pass(1.5);
        }
        Assert.Empty(match.SentTo<InactivityWarning>(match.A));
        await match.LeaveAsync(match.A);

        Assert.True(Assert.Single(module.Published.OfType<PlayerLeftMatch>()).HasFinished);
        Assert.Empty(match.SentTo<MatchEnded>(match.B));
        Assert.NotNull(match.PromptOf(match.B));
    }

    private Task<TestModule> StartModuleAsync() => TestModule.StartAsync(database.ConnectionString);
}

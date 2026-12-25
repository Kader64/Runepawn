using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class DieTests
{
    private const float Step = 1 / 120f;
    /// <summary>No jump can be seen between two frames below this.</summary>
    private const float MostDegrees = 20, MostWay = 0.25f;

    public static TheoryData<int> Values => [1, 2, 3, 4, 5, 6];

    [Theory]
    [MemberData(nameof(Values))]
    public void Die_of_the_viewer_flies_smoothly_from_where_it_stood_to_the_rolled_value(int value)
    {
        const double waited = 4.3;
        var frames = Frames(DieMotion.InPlace.Seconds).Select(t => DieMotion.InPlace.Throw(t, value, waited)).ToList();

        var wait = DieMotion.InPlace.Wait(waited);
        Assert.True(Degrees(wait.Turn, frames[0].Turn) < 0.5f);
        Assert.Equal(value, DiceFaces.Front(frames[^1].Turn));
        Assert.True(Degrees(DieMotion.InPlace.Rest(value), frames[^1].Turn) < 0.5f);
        Assert.Equal(0, frames[^1].Height, 3);
        AssertSmooth([.. frames.Select(f => (f.Turn, new Vector3(0, f.Height, 0)))]);
    }

    [Theory]
    [MemberData(nameof(Values))]
    public void Die_of_an_opponent_rolls_smoothly_to_its_place_with_the_rolled_value_on_top(int value)
    {
        foreach (var way in new[] { Vector3.Left, Vector3.Forward, new Vector3(1, 0, -1) })
        {
            var shown = DieMotion.OnBoard.Rest(3);
            var frames = Frames(DieMotion.OnBoard.Seconds).Select(t => DieMotion.OnBoard.Throw(t, value, shown, way)).ToList();

            Assert.True(Degrees(shown, frames[0].Turn) < 0.5f);
            Assert.True(frames[0].Place.DistanceTo(new Vector3(0, 0.5f, 0)) < 0.01f);
            Assert.Equal(value, DiceFaces.Top(frames[^1].Turn));
            Assert.True(frames[^1].Place.DistanceTo(new Vector3(0, 0.5f, 0)) < 0.01f);
            Assert.All(frames, frame => Assert.True(frame.Place.Y > 0.49f, "The die is under the ground."));
            // It stays inside the base, away from the pawns.
            Assert.All(frames, frame => Assert.True(new Vector2(frame.Place.X, frame.Place.Z).Length() < 1.01f));
            AssertSmooth(frames);
        }
    }

    [Fact]
    public void Caption_adds_what_the_die_does_not_show()
    {
        var view = View(roll: 4, round: 5, []);
        Assert.Equal("", RollCaption.Of(view, [Move(0, 14)]));
        Assert.Equal("4 + 2", RollCaption.Of(View(roll: 4, round: 5, [StatusEffects.Speed]), [Move(0, 16)]));
        Assert.Equal("4 × 2", RollCaption.Of(View(roll: 4, round: 31, []), [Move(0, 18)]));
        Assert.Equal("4 × 2 + 2", RollCaption.Of(View(roll: 4, round: 31, [StatusEffects.Speed]), [Move(0, 20)]));
        Assert.Equal("", RollCaption.Of(View(roll: 6, round: 5, [StatusEffects.Speed]), [Move(1, 0)]));
    }

    /// <summary>Pawn 0 stands on the tile 10 of the viewer, and pawn 1 in the start base.</summary>
    private static GameView View(int roll, int round, IReadOnlyList<StatusEffectId> waiting)
    {
        var start = Board.StartTiles[2][0];
        PawnState[] pawns =
        [
            new(new PawnRef(0, 0), PawnTypes.Wolf, new PawnLocation(PawnZone.Track, start + 10), 10, null, false, []),
            new(new PawnRef(0, 1), PawnTypes.Wizard, new PawnLocation(PawnZone.StartBase, 0), null, null, false, []),
        ];
        return new GameView(0, 0, 9, TurnPhase.ChooseMove, roll, [new SeatState(0, Commanders.Oracle, null, pawns) { WaitingEffects = waiting }, new SeatState(1, Commanders.Oracle, null, [])], [], [])
            with { Round = round, DoubleMovesFromRound = 31, LastRound = 60 };
    }

    private static LegalAction Move(int slot, int steps) =>
        new(new MovePawn(new PawnRef(0, slot)), new PawnLocation(PawnZone.Track, Board.StartTiles[2][0] + steps), []);

    private static IEnumerable<float> Frames(float seconds) =>
        Enumerable.Range(0, (int)(seconds / Step) + 1).Select(i => i * Step).Append(seconds);

    private static void AssertSmooth(IReadOnlyList<(Quaternion Turn, Vector3 Place)> frames)
    {
        for (var i = 1; i < frames.Count; i++)
        {
            Assert.True(Degrees(frames[i - 1].Turn, frames[i].Turn) < MostDegrees, $"The die jumps by {Degrees(frames[i - 1].Turn, frames[i].Turn)} degrees in the frame {i}.");
            Assert.True(frames[i - 1].Place.DistanceTo(frames[i].Place) < MostWay, $"The die jumps in the frame {i}.");
        }
    }

    private static float Degrees(Quaternion a, Quaternion b) => Mathf.RadToDeg(2 * Mathf.Acos(Mathf.Min(1, Mathf.Abs(a.Normalized().Dot(b.Normalized())))));
}

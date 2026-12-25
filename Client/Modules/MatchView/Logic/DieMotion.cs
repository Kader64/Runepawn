using Godot;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// How the die moves when it is thrown. The movement is calculated backwards from the face that the server has rolled, so the die never
/// has to be corrected at the end. Sizes are in edges of the die.
/// </summary>
internal static class DieMotion
{
    private static Quaternion X(float degrees) => new(Vector3.Right, Mathf.DegToRad(degrees));
    private static Quaternion Y(float degrees) => new(Vector3.Up, Mathf.DegToRad(degrees));
    private static Quaternion Z(float degrees) => new(Vector3.Back, Mathf.DegToRad(degrees));

    /// <summary>A flight or a bounce: how long, how high and how far the die turns in it, in degrees.</summary>
    private readonly record struct Hop(float Seconds, float Height, float Turn);

    /// <summary>The die next to the player's banner, seen from the front. It is thrown up and lands in the same place.</summary>
    public static class InPlace
    {
        private const float TurnSeconds = 9, SwaySeconds = 3, SwayHeight = 0.05f;
        /// <summary>At the end the die still rocks a little.</summary>
        private const float RockSeconds = 0.14f, RockDegrees = 3;
        private static readonly Vector3 Axis = new Vector3(-0.94f, 0.34f, 0).Normalized();
        private static readonly Hop[] Hops = [new(0.62f, 1.25f, 560), new(0.34f, 0.38f, 200), new(0.17f, 0.09f, 14)];

        public static readonly float Seconds = Hops.Sum(hop => hop.Seconds) + RockSeconds;

        /// <summary>Stands on its corner and turns slowly.</summary>
        public static (Quaternion Turn, float Height) Wait(double seconds) =>
            (Waiting((float)(seconds % TurnSeconds)), SwayHeight * Mathf.Sin((float)(seconds % SwaySeconds) / SwaySeconds * Mathf.Tau));

        /// <summary>The value looks at the player, and two other faces show that it is a die.</summary>
        public static Quaternion Rest(int value) => X(64) * Y(-24) * DiceFaces.Rotation(value);

        /// <param name="waited">When the player touched it, in the time of <see cref="Wait"/>.</param>
        public static (Quaternion Turn, float Height) Throw(float time, int value, double waited)
        {
            var left = Hops.Sum(hop => hop.Turn);
            for (var i = 0; i < Hops.Length; i++)
            {
                var hop = Hops[i];
                left -= hop.Turn;
                if (time >= hop.Seconds)
                {
                    time -= hop.Seconds;
                    continue;
                }

                var t = time / hop.Seconds;
                var height = 4 * hop.Height * t * (1 - t);
                if (i > 0) return (Before(left + hop.Turn * (1 - t)), height);
                return (FromWaiting(Waiting((float)(waited % TurnSeconds)), Before(left + hop.Turn), t) * Before(left + hop.Turn * (1 - SoftStart(t))), height);
            }

            var rock = Mathf.Min(1, time / RockSeconds);
            return (Before(-RockDegrees * Mathf.Sin(Mathf.Pi * rock) * (1 - rock)), 0);

            Quaternion Before(float degrees) => new Quaternion(Axis, -Mathf.DegToRad(degrees)) * Rest(value);
        }

        private static Quaternion Waiting(float time) => X(24) * Y(360 * time / TurnSeconds) * X(35.26f) * Z(45) * DiceFaces.Rotation(6);
    }

    /// <summary>The die of an opponent, thrown up from the middle of their base and rolling over its edge back to it.</summary>
    public static class OnBoard
    {
        private const float TipSeconds = 0.17f, TipDegrees = 62;
        private const float RockSeconds = 0.16f, RockDegrees = 5;
        private const float Yaw = -0.62f;
        /// <summary>How far before its place each part of the way ends.</summary>
        private static readonly float[] Before = [0.9f, 0.65f, 0.45f];
        private static readonly Hop[] Hops = [new(0.6f, 2.4f, 720), new(0.34f, 2.1f, 330), new(0.19f, 0.45f, 105)];

        public static readonly float Seconds = Hops.Sum(hop => hop.Seconds) + TipSeconds + RockSeconds;

        public static Quaternion Rest(int value) => new Quaternion(Vector3.Up, Yaw) * DiceFaces.Rotation(value);

        /// <param name="shown">How the die lay before.</param>
        /// <param name="way">Horizontal, where it rolls.</param>
        /// <returns>The middle of the die from the middle of its place on the ground.</returns>
        public static (Quaternion Turn, Vector3 Place) Throw(float time, int value, Quaternion shown, Vector3 way)
        {
            var yaw = new Quaternion(Vector3.Up, Yaw);
            var rest = Rest(value);
            // It rolls over the edge it will rest on: the horizontal axis of the resting die closest to a right angle with the way.
            var across = Vector3.Up.Cross(way.Normalized());
            var axis = new[] { yaw * Vector3.Right, yaw * Vector3.Left, yaw * Vector3.Forward, yaw * Vector3.Back }.MaxBy(a => a.Dot(across));
            var forward = axis.Cross(Vector3.Up).Normalized();

            var left = Hops.Sum(hop => hop.Turn) + TipDegrees;
            var (from, floor) = (0f, 0.5f);
            for (var i = 0; i < Hops.Length; i++)
            {
                var hop = Hops[i];
                left -= hop.Turn;
                var (to, end) = (Before[i], Support(Turned(left)));
                if (time >= hop.Seconds)
                {
                    time -= hop.Seconds;
                    (from, floor) = (to, end);
                    continue;
                }

                var t = time / hop.Seconds;
                var turn = i > 0
                    ? Turned(left + hop.Turn * (1 - t))
                    : FromWaiting(shown, Turned(left + hop.Turn), t) * Turned(left + hop.Turn * (1 - SoftStart(t)));
                return (turn, -forward * Mathf.Lerp(from, to, t) + Vector3.Up * (Mathf.Lerp(floor, end, t) + 4 * hop.Height * t * (1 - t)));
            }

            if (time < TipSeconds)
            {
                var t = time / TipSeconds;
                // Falls faster and faster onto the face it stays on.
                var turn = Turned(TipDegrees * (1 - 0.65f * t - 0.35f * t * t));
                return (turn, -forward * from * (1 - t) + Vector3.Up * Support(turn));
            }

            var rock = Mathf.Min(1, (time - TipSeconds) / RockSeconds);
            var last = Turned(RockDegrees * Mathf.Sin(Mathf.Pi * rock) * (1 - rock));
            return (last, Vector3.Up * Support(last));

            Quaternion Turned(float degreesLeft) => new Quaternion(axis, -Mathf.DegToRad(degreesLeft)) * rest;
        }

        /// <summary>How high the middle of a turned die is above the ground it touches.</summary>
        private static float Support(Quaternion turn) =>
            (Mathf.Abs((turn * Vector3.Right).Y) + Mathf.Abs((turn * Vector3.Up).Y) + Mathf.Abs((turn * Vector3.Back).Y)) / 2;
    }

    /// <summary>The spin starts softly and then stays even, as in a free flight.</summary>
    private static float SoftStart(float t) => t < 0.3f ? t * t / 0.6f / 0.85f : (t - 0.15f) / 0.85f;

    /// <summary>What is left of the difference between how the die lay and where the calculated movement starts.</summary>
    private static Quaternion FromWaiting(Quaternion shown, Quaternion start, float t)
    {
        var difference = (shown * start.Inverse()).Normalized();
        if (difference.W < 0) difference = -difference;
        return difference.Slerp(Quaternion.Identity, Mathf.SmoothStep(0, 1, t));
    }
}

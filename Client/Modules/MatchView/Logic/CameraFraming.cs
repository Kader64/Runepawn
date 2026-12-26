using Godot;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>Finds the camera position that fits the board between the top and bottom panels on any screen.</summary>
internal static class CameraFraming
{
    /// <summary>With the rim around the tiles.</summary>
    private const float BoardHalf = 6.25f;
    /// <summary>Pawns at the far edge must fit too.</summary>
    private const float PawnHeight = 1.6f;

    /// <summary>Must fit between the panels.</summary>
    private static readonly Vector3[] Corners =
    [
        new(-BoardHalf, 0, BoardHalf), new(BoardHalf, 0, BoardHalf),
        new(-BoardHalf, PawnHeight, -BoardHalf), new(BoardHalf, PawnHeight, -BoardHalf),
    ];

    /// <summary>
    /// Must fit between the sides of the screen: the widest part of the near start base, so that all tiles fit too.
    /// The empty near corners may be cut, because larger tiles matter more on a phone.
    /// </summary>
    private static readonly Vector3[] Sides = [new(-5.65f, 0, 3.5f), new(5.65f, 0, 3.5f)];

    private const float LowestPitch = 0.85f;
    /// <summary>Steeper than this the pawns' faces are hard to see.</summary>
    private const float SteepestPitch = 1.2f;

    /// <summary>Takes the angle that shows the board the largest, so a short screen looks at it from a lower angle.</summary>
    /// <param name="horizontalFov">In radians.</param>
    /// <param name="aspect">Screen height divided by its width.</param>
    /// <param name="top">Free area, 0 is the top of the screen and 1 the bottom.</param>
    public static Transform3D Fit(float horizontalFov, float aspect, float top, float bottom) =>
        Enumerable.Range(0, 7)
            .Select(i => Fit(Mathf.Lerp(LowestPitch, SteepestPitch, i / 6f), horizontalFov, aspect, top, bottom))
            .MaxBy(fit => fit.Area).Camera;

    private static (Transform3D Camera, float Area) Fit(float pitch, float horizontalFov, float aspect, float top, float bottom)
    {
        var basis = new Basis(Vector3.Right, -pitch);
        var scale = 1 / Mathf.Tan(horizontalFov / 2);
        var (near, far) = (12f, 200f);
        for (var i = 0; i < 40; i++)
        {
            var distance = (near + far) / 2;
            if (Fits(distance)) far = distance; else near = distance;
        }
        var camera = new Transform3D(basis, Origin(far));
        return (camera, Project(camera.Origin).Area);

        bool Fits(float distance)
        {
            var box = Project(Origin(distance));
            return box.Position.X >= -1 && box.End.X <= 1 && box.Position.Y >= top - 0.0005f && box.End.Y <= bottom + 0.0005f;
        }

        // Moves the camera along its own up axis until the board is in the middle of the free area.
        Vector3 Origin(float distance)
        {
            var (low, high) = (-distance, distance);
            for (var i = 0; i < 40; i++)
            {
                var shift = (low + high) / 2;
                var box = Project(basis * new Vector3(0, shift, distance));
                if (box.GetCenter().Y < (top + bottom) / 2) low = shift; else high = shift;
            }
            return basis * new Vector3(0, (low + high) / 2, distance);
        }

        // X from -1 to 1, Y from 0 (top) to 1 (bottom).
        Rect2 Project(Vector3 origin)
        {
            var (xs, ys) = (Sides.Select(p => OnScreen(p).X).ToList(), Corners.Select(p => OnScreen(p).Y).ToList());
            return new Rect2(xs.Min(), ys.Min(), xs.Max() - xs.Min(), ys.Max() - ys.Min());

            Vector2 OnScreen(Vector3 point)
            {
                var local = basis.Inverse() * (point - origin);
                var depth = Mathf.Max(-local.Z, 0.01f);
                return new Vector2(local.X * scale / depth, 0.5f - local.Y * scale / depth / aspect / 2);
            }
        }
    }
}

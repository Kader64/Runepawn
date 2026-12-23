using Godot;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>The die model at zero rotation shows 1 on +Y, 2 on +Z, 3 on +X, 4 on -X, 5 on -Z and 6 on -Y.</summary>
internal static class DiceFaces
{
    /// <summary>Rotation that puts the value on top.</summary>
    public static Quaternion Rotation(int value) => value switch
    {
        1 => Quaternion.Identity,
        2 => new Quaternion(Vector3.Right, -Mathf.Pi / 2),
        3 => new Quaternion(Vector3.Back, Mathf.Pi / 2),
        4 => new Quaternion(Vector3.Back, -Mathf.Pi / 2),
        5 => new Quaternion(Vector3.Right, Mathf.Pi / 2),
        6 => new Quaternion(Vector3.Right, Mathf.Pi),
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "A die has faces 1-6."),
    };
}

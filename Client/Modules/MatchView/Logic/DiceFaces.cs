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

    /// <summary>The value on top of a die that lies like this.</summary>
    public static int Top(Quaternion turn) => Towards(turn, Vector3.Up);

    /// <summary>The value that looks at a camera in front of the die.</summary>
    public static int Front(Quaternion turn) => Towards(turn, Vector3.Back);

    private static int Towards(Quaternion turn, Vector3 direction) =>
        Enumerable.Range(1, 6).MaxBy(value => (turn.Normalized() * (Rotation(value).Inverse() * Vector3.Up)).Dot(direction));
}

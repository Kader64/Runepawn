using Godot;

namespace Runepawn.Client.Menu;

/// <summary>Simple rune shapes drawn with lines. Coordinates run from -1 to 1.</summary>
internal static class Runes
{
    private static readonly Vector2[][][] Shapes =
    [
        [[new(-0.4f, 1), new(-0.4f, -1)], [new(-0.4f, -0.1f), new(0.5f, -0.9f)], [new(-0.4f, 0.5f), new(0.5f, -0.3f)]],
        [[new(0.45f, -0.9f), new(-0.45f, 0), new(0.45f, 0.9f)]],
        [[new(-0.5f, 1), new(-0.5f, -1), new(0.45f, -0.5f), new(-0.5f, 0), new(0.5f, 1)]],
        [[new(-0.6f, 1), new(-0.6f, -1), new(0.6f, 1), new(0.6f, -1), new(-0.6f, 1)]],
        [[new(0, -0.9f), new(0.6f, 0), new(0, 0.9f), new(-0.6f, 0), new(0, -0.9f)]],
        [[new(-0.5f, 1), new(-0.5f, -1), new(0.5f, -0.3f), new(0.5f, 1)]],
        [[new(-0.6f, 1), new(-0.6f, -1), new(0.6f, 0)], [new(0.6f, 1), new(0.6f, -1), new(-0.6f, 0)]],
        [[new(-0.5f, 1), new(-0.5f, -1)], [new(0.5f, 1), new(0.5f, -1)], [new(-0.5f, -0.35f), new(0.5f, 0.35f)]],
    ];

    public static int Count => Shapes.Length;

    public static void Draw(CanvasItem canvas, int index, Vector2 center, float size, Color color, float width)
    {
        foreach (var line in Shapes[index % Shapes.Length])
            canvas.DrawPolyline([.. line.Select(point => center + point * size)], color, width, antialiased: true);
    }
}

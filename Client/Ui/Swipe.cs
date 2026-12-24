using Godot;

namespace Runepawn.Client.Ui;

/// <summary>Decides what a finger does, the same way for lists and for pages that change with a swipe, so that only one of them moves.</summary>
internal static class Swipe
{
    /// <summary>Movement in pixels after which a touch gets its direction. It keeps that direction until the finger leaves.</summary>
    public const float Threshold = 24;
    /// <summary>A slanted movement scrolls the list, because that is what players do most.</summary>
    private const float Sideways = 1.3f;

    public static bool IsDecided(Vector2 moved) => moved.Length() >= Threshold;

    public static bool IsSideways(Vector2 moved) => Math.Abs(moved.X) >= Math.Abs(moved.Y) * Sideways;
}

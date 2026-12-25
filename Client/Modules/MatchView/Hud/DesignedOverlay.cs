using Godot;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// A screen over the whole match, designed 1080 wide for a tall and for a short phone. Heights between them are interpolated,
/// and a still shorter screen makes everything smaller.
/// </summary>
/// <param name="shortHeight">Height of the design for a short phone.</param>
internal abstract partial class DesignedOverlay(float shortHeight) : Control
{
    protected const float DesignWidth = 1080;
    private const float Tall = 2400;

    private float _tallness;

    /// <summary>Everything that has to stay in the safe area, in the size of the design.</summary>
    protected Control Content { get; } = new() { MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>Puts <see cref="Content"/> in the safe area, which is the parent of the overlay.</summary>
    /// <returns>The scale of the design.</returns>
    protected float FitContent()
    {
        var safe = GetParent<Control>().Size;
        var scale = Mathf.Min(1, Mathf.Min(safe.X / DesignWidth, safe.Y / shortHeight));
        _tallness = Mathf.Clamp((safe.Y - shortHeight) / (Tall - shortHeight), 0, 1);
        Content.Scale = Vector2.One * scale;
        Content.Position = new Vector2((safe.X - DesignWidth * scale) / 2, Mathf.Max(0, safe.Y - Tall) / 2) - new Vector2(OffsetLeft, OffsetTop);
        return scale;
    }

    /// <summary>A height or a place between the two designs. Call <see cref="FitContent"/> first.</summary>
    protected float At(float onTall, float onShort) => Mathf.Lerp(onShort, onTall, _tallness);

    /// <summary>In the middle of the design.</summary>
    protected static void Place(Control part, float top, float width, float height, float scale = 1)
    {
        part.Position = new Vector2((DesignWidth - width) / 2, top);
        part.Size = new Vector2(width, height) / scale;
    }
}

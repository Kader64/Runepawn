using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>
/// Places its children by a design made for a tall and for a short screen, 1080 wide. Heights between them are interpolated.
/// A still taller screen spreads the parts, a still shorter one makes all of them smaller.
/// </summary>
internal abstract partial class DesignedPage : Container
{
    private const float DesignWidth = 1080;

    /// <param name="Spread">Part of the additional height of a very tall screen that is added above this part.</param>
    protected readonly record struct Place(Rect2 OnTall, Rect2 OnShort, float Spread);

    /// <summary>Heights of the page in the two designs.</summary>
    protected abstract (float Tall, float Short) Heights { get; }

    /// <summary>Areas of the children by their names.</summary>
    protected abstract IReadOnlyDictionary<string, Place> Places { get; }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren) Arrange();
    }

    private void Arrange()
    {
        var (tall, @short) = Heights;
        var tallness = Math.Clamp((Size.Y - @short) / (tall - @short), 0, 1);
        var extra = Math.Max(Size.Y - tall, 0);
        var scale = Math.Min(Size.Y / @short, 1);
        var left = (Size.X - DesignWidth * scale) / 2;

        foreach (var (name, place) in Places)
        {
            // Pages that share a design may lack some of its parts.
            if (GetNodeOrNull<Control>(name) is not { } part) continue;
            var position = place.OnShort.Position.Lerp(place.OnTall.Position, tallness) + new Vector2(0, extra * place.Spread);
            var size = place.OnShort.Size.Lerp(place.OnTall.Size, tallness);
            PlaceScaled(part, new Rect2(position * scale + new Vector2(left, 0), size), scale);
        }
        Arranged(scale);
    }

    /// <summary>Called after the children have got their places.</summary>
    protected virtual void Arranged(float scale)
    {
    }

    /// <summary>Texts and frames have a smallest size, so a part is scaled instead of getting a smaller area.</summary>
    protected void PlaceScaled(Control part, Rect2 area, float scale)
    {
        // The gems on the frame of the large button need this height, so a lower one is a scaled button.
        const float largeButton = 230;
        var fit = part.ThemeTypeVariation == ThemeVariations.PrimaryLargeButton ? Math.Min(1, area.Size.Y / largeButton) : 1;
        FitChildInRect(part, new Rect2(area.Position, area.Size / fit));
        part.Scale = new Vector2(scale, scale) * fit;
    }
}

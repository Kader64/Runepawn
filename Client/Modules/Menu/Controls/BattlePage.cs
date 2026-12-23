using Godot;

namespace Runepawn.Client.Menu;

/// <summary>
/// Places the parts of the Battle tab. The design exists for a tall and for a short screen, and heights between them are
/// interpolated. A still taller screen spreads the parts, a still shorter one makes all of them smaller.
/// </summary>
internal sealed partial class BattlePage : Container
{
    private const float DesignWidth = 1080;

    /// <summary>Page heights of the two designs: a 1080x2400 and a 1080x1920 screen without the tab bar.</summary>
    private const float Tall = 2150, Short = 1670;

    /// <param name="Spread">Part of the additional height of a very tall screen that is added above this part.</param>
    private readonly record struct Place(Rect2 OnTall, Rect2 OnShort, float Spread);

    private static readonly Dictionary<string, Place> Places = new()
    {
        ["Player"] = new(new(40, 96, 640, 140), new(40, 40, 640, 140), 0),
        ["Logo"] = new(new(42, 262, 996, 290), new(144, 192, 792, 231), 0.3f),
        ["Ornament"] = new(new(250, 556, 580, 34), new(250, 432, 580, 34), 0.3f),
        ["Showcase"] = new(new(0, 640, 1080, 900), new(72, 384, 936, 780), 0.6f),
        ["Mode"] = new(new(60, 1560, 960, 196), new(60, 1162, 960, 196), 0.8f),
        ["Play"] = new(new(140, 1794, 800, 250), new(140, 1368, 800, 250), 1),
    };

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren) Arrange();
    }

    private void Arrange()
    {
        var tallness = Math.Clamp((Size.Y - Short) / (Tall - Short), 0, 1);
        var extra = Math.Max(Size.Y - Tall, 0);
        var scale = Math.Min(Size.Y / Short, 1);
        var left = (Size.X - DesignWidth * scale) / 2;

        foreach (var (name, place) in Places)
        {
            var position = place.OnShort.Position.Lerp(place.OnTall.Position, tallness) + new Vector2(0, extra * place.Spread);
            var size = place.OnShort.Size.Lerp(place.OnTall.Size, tallness);
            PlaceScaled(GetNode<Control>(name), new Rect2(position * scale + new Vector2(left, 0), size), scale);
        }

        // The message lies over the podium, so nothing moves when it appears.
        var notice = GetNode<Control>("Notice");
        var mode = GetNode<Control>("Mode");
        var height = notice.GetCombinedMinimumSize().Y;
        PlaceScaled(notice, new Rect2(mode.Position.X, mode.Position.Y - (height + 12) * scale, mode.Size.X, height), scale);
    }

    /// <summary>Texts and frames have a smallest size, so a part is scaled instead of getting a smaller area.</summary>
    private void PlaceScaled(Control part, Rect2 area, float scale)
    {
        FitChildInRect(part, area);
        part.Scale = new Vector2(scale, scale);
    }
}

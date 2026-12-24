using Godot;
using Runepawn.Client.Ui;

namespace Runepawn.Client.Menu;

/// <summary>Places the parts of the Battle tab: a 1080x2400 and a 1080x1920 screen without the tab bar.</summary>
internal sealed partial class BattlePage : DesignedPage
{
    protected override (float Tall, float Short) Heights => (2150, 1670);

    protected override IReadOnlyDictionary<string, Place> Places { get; } = new Dictionary<string, Place>
    {
        ["Player"] = new(new(40, 96, 600, 132), new(40, 40, 600, 132), 0),
        ["Crowns"] = new(new(728, 64, 328, 88), new(728, 24, 328, 72), 0),
        ["Runes"] = new(new(728, 168, 328, 88), new(728, 108, 328, 72), 0),
        ["Logo"] = new(new(42, 256, 996, 290), new(170, 186, 740, 215), 0.3f),
        ["Ornament"] = new(new(250, 552, 580, 34), new(250, 408, 580, 34), 0.3f),
        ["Showcase"] = new(new(40, 610, 1000, 1000 / 1.2f), new(150, 410, 780, 650), 0.6f),
        ["Mode"] = new(new(160, 1536, 760, 168), new(160, 1100, 760, 168), 0.8f),
        ["Play"] = new(new(200, 1744, 680, 206), new(200, 1296, 680, 206), 0.9f),
        // In the place of Play.
        ["Block"] = new(new(200, 1744, 680, 206), new(200, 1296, 680, 206), 0.9f),
        ["BlockNote"] = new(new(40, 1968, 1000, 54), new(40, 1510, 1000, 54), 0.9f),
    };

    /// <summary>The message lies over the podium, so nothing moves when it appears.</summary>
    protected override void Arranged(float scale)
    {
        var notice = GetNode<Control>("Notice");
        var showcase = GetNode<Control>("Showcase");
        var mode = GetNode<Control>("Mode");
        var width = 960f;
        var height = notice.GetCombinedMinimumSize().Y;
        PlaceScaled(notice, new Rect2(showcase.Position.X + (showcase.Size.X - width) / 2 * scale, mode.Position.Y - (height + 12) * scale, width, height), scale);
    }
}

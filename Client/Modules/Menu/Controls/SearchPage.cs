using Godot;
using Runepawn.Client.Ui;

namespace Runepawn.Client.Menu;

/// <summary>
/// Places the parts of the search for an opponent. The place above the last button stays free until the player gets an offer,
/// so nothing moves when it comes.
/// </summary>
internal sealed partial class SearchPage : DesignedPage
{
    protected override (float Tall, float Short) Heights => (2400, 1720);

    protected override IReadOnlyDictionary<string, Place> Places { get; } = new Dictionary<string, Place>
    {
        ["SearchTitle"] = new(new(40, 244, 1000, 230), new(40, 72, 1000, 230), 0.3f),
        ["Ornament"] = new(new(200, 512, 680, 40), new(200, 328, 680, 40), 0.3f),
        ["Ring"] = new(new(130, 669, 820, 842), new(244, 434, 592, 608), 0.6f),
        ["SearchNote"] = new(new(40, 1768, 1000, 60), new(40, 1268, 1000, 60), 0.9f),
        ["SearchPlayers"] = new(new(40, 1552, 1000, 198), new(40, 1066, 1000, 198), 0.9f),
        ["SearchError"] = new(new(40, 1660, 1000, 130), new(40, 1160, 1000, 130), 0.9f),
        ["Offer"] = new(new(230, 1856, 620, 168), new(230, 1344, 620, 160), 0.9f),
        ["Cancel"] = new(new(330, 2048, 420, 150), new(330, 1528, 420, 150), 0.9f),
    };
}

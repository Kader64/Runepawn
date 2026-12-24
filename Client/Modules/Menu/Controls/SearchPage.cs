using Godot;
using Runepawn.Client.Ui;

namespace Runepawn.Client.Menu;

/// <summary>
/// Places the parts of the search for an opponent. The button stands where the login screen has its own,
/// and the ring is as far from the line above it as from the row above the button.
/// </summary>
internal sealed partial class SearchPage : DesignedPage
{
    protected override (float Tall, float Short) Heights => (2400, 1720);

    protected override IReadOnlyDictionary<string, Place> Places { get; } = new Dictionary<string, Place>
    {
        ["SearchTitle"] = new(new(40, 244, 1000, 230), new(40, 72, 1000, 230), 0.3f),
        ["Ornament"] = new(new(200, 512, 680, 40), new(200, 328, 680, 40), 0.3f),
        ["Ring"] = new(new(130, 669, 820, 842), new(244, 434, 592, 608), 0.6f),
        ["SearchSlow"] = new(new(40, 1740, 1000, 60), new(40, 1204, 1000, 60), 0.9f),
        ["SearchPlayers"] = new(new(40, 1622, 1000, 198), new(40, 1106, 1000, 198), 0.9f),
        ["SearchError"] = new(new(40, 1705, 1000, 130), new(40, 1174, 1000, 130), 0.9f),
        ["Cancel"] = new(new(330, 1870, 420, 150), new(330, 1334, 420, 150), 0.9f),
    };
}

using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Menu;

/// <summary>Places the parts of the loading and login screens, which differ only in what lies below the podium.</summary>
internal sealed partial class WelcomePage : DesignedPage
{
    /// <summary>Pawns shown before the player has a loadout.</summary>
    private static readonly PawnTypeId[] Pawns = [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Jester, PawnTypes.Assassin];

    protected override (float Tall, float Short) Heights => (2400, 1720);

    protected override IReadOnlyDictionary<string, Place> Places { get; } = new Dictionary<string, Place>
    {
        ["Logo"] = new(new(42, 250, 996, 290), new(42, 90, 996, 290), 0.3f),
        ["Ornament"] = new(new(200, 552, 680, 40), new(200, 392, 680, 40), 0.3f),
        ["Intro"] = new(new(60, 606, 960, 140), new(60, 442, 960, 140), 0.3f),
        ["Showcase"] = new(new(0, 800, 1080, 900), new(120, 590, 840, 700), 0.6f),
        ["Actions"] = new(new(90, 1836, 900, 380), new(90, 1330, 900, 360), 0.9f),
        ["Guest"] = new(new(180, 1850, 720, 190), new(180, 1312, 720, 190), 0.9f),
        ["Below"] = new(new(90, 2070, 900, 200), new(90, 1526, 900, 180), 0.9f),
    };

    public override void _Ready() => GetNode<PawnPodium>("Showcase").ShowPawns(Pawns);
}

using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Four small pawns: gold for each one that has reached home.</summary>
internal sealed partial class HomeRow : HBoxContainer
{
    private readonly TextureRect[] _pawns =
        [.. Enumerable.Range(0, Board.PawnsPerPlayer).Select(_ => HudStyle.Picture(null, new Vector2(58, 70)))];

    /// <summary>One of <see cref="UiNames"/>.</summary>
    public string HomeIcon { get; init; } = UiNames.IconPawnHome;

    public HomeRow()
    {
        HudStyle.Spaced(this, Spacing.Filters);
        foreach (var pawn in _pawns) AddChild(pawn);
        Show(0);
    }

    public void Show(int count)
    {
        for (var i = 0; i < _pawns.Length; i++)
            _pawns[i].Texture = Look.Ui(i < count ? HomeIcon : UiNames.IconPawnNotHome);
    }
}

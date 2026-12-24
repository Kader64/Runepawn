using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.ShopView;

/// <summary>The round wall of the tower, from one picture that continues above and below itself.</summary>
internal sealed partial class Wall : Control
{
    private Texture2D _stones = null!;

    public Wall()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public override void _Ready()
    {
        _stones = Look.Ui(UiNames.ShopWall);
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        // Its edges are darker, so on a wide screen it is stretched instead of repeated sideways.
        var height = Size.X * _stones.GetHeight() / _stones.GetWidth();
        for (var y = 0f; y < Size.Y; y += height) DrawTextureRect(_stones, new Rect2(0, y, Size.X, height), tile: false);
    }
}

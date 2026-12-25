using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>Rays of light behind what the player won or bought. They turn slowly for as long as they are visible.</summary>
internal sealed partial class Rays : TextureRect
{
    /// <summary>Of a whole turn. Slow, so that what is in front stays the most important.</summary>
    private const float TurnSeconds = 24;

    public Rays()
    {
        ExpandMode = ExpandModeEnum.IgnoreSize;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready() => Texture = Look.Ui(UiNames.Rays);

    public override void _Process(double delta)
    {
        if (IsVisibleInTree()) Rotation = Mathf.PosMod(Rotation + Mathf.Tau / TurnSeconds * (float)delta, Mathf.Tau);
    }

    /// <param name="middle">Where the light comes from.</param>
    public void Place(Vector2 middle, float size)
    {
        Size = Vector2.One * size;
        PivotOffset = Size / 2;
        Position = middle - Size / 2;
    }
}

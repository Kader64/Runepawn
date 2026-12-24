using Godot;

namespace Runepawn.Client.LoadoutView;

/// <summary>What a figure stands on: its shadow, and in the details window also a lit alcove behind it.</summary>
internal sealed partial class Stage : Control
{
    public const float Corner = 44;

    [Export] public bool HasAlcove { get; set; }
    /// <summary>Half of the shadow's width and height.</summary>
    [Export] public Vector2 Shadow { get; set; }
    /// <summary>Distance from the bottom to the middle of the shadow.</summary>
    [Export] public float ShadowHeight { get; set; }

    /// <summary>Fills the alcove instead of the light. Its middle part is shown.</summary>
    public Texture2D? Backdrop { get; set; }

    private static readonly GradientTexture2D Light = new()
    {
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1, 0.5f),
        Gradient = new Gradient { Offsets = [0, 1], Colors = [new Color("c3a4f0"), new Color("c3a4f0") { A = 0 }] },
    };

    public Stage() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw()
    {
        if (HasAlcove)
        {
            var (w, h) = (Size.X, Size.Y);
            Vector2[] shape =
            [
                new(Corner, 0), new(w - Corner, 0), new(w, Corner), new(w, h - Corner),
                new(w - Corner, h), new(Corner, h), new(0, h - Corner), new(0, Corner),
            ];
            if (Backdrop is null)
            {
                DrawColoredPolygon(shape, Colors.White, (Vector2[])[.. shape.Select(point => point / Size)], Light);
            }
            else
            {
                var part = h / w * Backdrop.GetWidth() / Backdrop.GetHeight();
                DrawColoredPolygon(shape, Colors.White, (Vector2[])[.. shape.Select(point => new Vector2(point.X / w, 0.5f + (point.Y / h - 0.5f) * part))], Backdrop);
            }
        }

        if (Shadow == Vector2.Zero) return;
        DrawSetTransform(new Vector2(Size.X / 2, Size.Y - ShadowHeight), 0, new Vector2(1, Shadow.Y / Shadow.X));
        DrawCircle(Vector2.Zero, Shadow.X, new Color(0.106f, 0.067f, 0.2f, 0.4f), antialiased: true);
    }
}

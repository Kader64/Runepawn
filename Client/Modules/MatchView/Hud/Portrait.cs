using Godot;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The upper part of a character, cut to a frame.</summary>
internal sealed partial class Portrait : Control
{
    private readonly float _zoom;
    private readonly float _cut;
    private readonly TextureRect _picture = HudStyle.Picture(null);

    /// <param name="zoom">Width of the picture compared with the frame.</param>
    /// <param name="cut">Part of the picture above the head that is cut off.</param>
    public Portrait(float zoom, float cut = 0.1f)
    {
        (_zoom, _cut) = (zoom, cut);
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_picture);
        Resized += Fit;
    }

    public Texture2D? Texture
    {
        get => _picture.Texture;
        set
        {
            _picture.Texture = value;
            Fit();
        }
    }

    private void Fit()
    {
        if (_picture.Texture is not { } texture) return;
        var width = Size.X * _zoom;
        _picture.Size = new Vector2(width, width * texture.GetHeight() / texture.GetWidth());
        _picture.Position = new Vector2((Size.X - width) / 2, -_picture.Size.Y * _cut);
    }
}

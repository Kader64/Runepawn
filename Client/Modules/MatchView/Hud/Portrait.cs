using Godot;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The upper part of a character, cut to a frame.</summary>
internal sealed partial class Portrait : Control
{
    private readonly float _zoom;
    private readonly TextureRect _picture = HudStyle.Picture(null);

    /// <param name="zoom">Width of the picture compared with the frame.</param>
    public Portrait(float zoom)
    {
        _zoom = zoom;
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
        // The space above the head is cut too.
        _picture.Position = new Vector2((Size.X - width) / 2, -_picture.Size.Y * 0.1f);
    }
}

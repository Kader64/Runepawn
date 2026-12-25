using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Ui;

/// <summary>The commander of a player in a circle, with the same picture as on the character card. It fills its size, which has to be a square.</summary>
internal sealed partial class RoundPortrait : Control
{
    /// <summary>In parts of the whole: the field of the rim files is 240.</summary>
    private const float Inset = 26 / 240f, LightSize = 1.3f;
    /// <summary>Cuts a picture to the circle, which is given in the units of the picture.</summary>
    private const string CircleShader = """
        shader_type canvas_item;
        uniform vec2 middle;
        uniform float radius;
        varying vec2 place;
        void vertex() { place = VERTEX; }
        void fragment() { COLOR.a *= 1.0 - smoothstep(radius - 1.0, radius, distance(place, middle)); }
        """;
    private static readonly Color Dark = new(UiColors.Dimmed, 1);
    private static Shader? _circle;

    private readonly TextureRect _light = Look.Picture(Look.Ui(UiNames.Light), default);
    private readonly TextureRect _rim = Look.Picture(null, default);
    private readonly TextureRect _background = Look.Picture(Look.CardLayer(CardNames.CommanderBackground), default, TextureRect.StretchModeEnum.Scale);
    private readonly TextureRect _figure = Look.Picture(null, default, TextureRect.StretchModeEnum.Scale);
    private CommanderId? _commander;

    public RoundPortrait()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        foreach (var part in new[] { _light, _rim, _background, _figure }) AddChild(part);
        _circle ??= new Shader { Code = CircleShader };
        foreach (var part in new[] { _background, _figure }) part.Material = new ShaderMaterial { Shader = _circle };
        _light.Visible = false;
        Resized += Arrange;
    }

    /// <param name="commander"><c>null</c> until it is known.</param>
    /// <param name="rim">One of <see cref="UiNames"/>.</param>
    /// <param name="isDark">Its ability cannot be used now.</param>
    /// <param name="hasLight">It waits for a touch.</param>
    public void Show(CommanderId? commander, string rim, bool isDark = false, bool hasLight = false)
    {
        if (commander is { } id && commander != _commander)
        {
            _commander = id;
            _figure.Texture = Look.CardLayer(CardNames.Figure(id));
        }
        _rim.Texture = Look.Ui(rim);
        _light.Visible = hasLight;
        _background.Modulate = _figure.Modulate = isDark ? Dark : Colors.White;
    }

    private void Arrange()
    {
        var side = Size.X;
        _rim.Size = Size;
        (_light.Position, _light.Size) = (Size * (1 - LightSize) / 2, Size * LightSize);
        var inner = side * (1 - 2 * Inset);
        // The head is in the middle, and the circle cuts the body.
        Cut(_background, new Rect2(-0.05f, -0.02f, 1.1f, 1.2f));
        Cut(_figure, new Rect2(-0.06f, 0, 1.12f, 1.217f));

        void Cut(TextureRect picture, Rect2 part)
        {
            (picture.Position, picture.Size) = (Vector2.One * side * Inset + part.Position * inner, part.Size * inner);
            var material = (ShaderMaterial)picture.Material;
            material.SetShaderParameter("middle", Size / 2 - picture.Position);
            material.SetShaderParameter("radius", inner / 2);
        }
    }
}

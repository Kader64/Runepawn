using System.Globalization;
using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One effect as an icon with a dark edge, readable on the plate of every player. With the head of a pawn it works only on that pawn.</summary>
internal sealed partial class EffectIcon : Control
{
    private const int NumberOutline = 10;
    /// <summary>The upper part of a figure, in parts of its width.</summary>
    private const float HeadHeight = 0.78f;
    private const int EdgePoints = 12;

    private readonly Texture2D? _icon, _head;
    private readonly float _edge;

    public EffectIcon(PlayerEffect effect, int size) : this(size, new Vector2(effect.Pawn is null ? size : size * 2, size))
    {
        _icon = Look.Ui(UiNames.Effect(effect.Id));
        if (effect.Pawn is { } pawn) _head = Look.CardLayer(CardNames.Figure(pawn));
        if (effect.Turns is not { } turns) return;
        var number = Number(turns.ToString(CultureInfo.InvariantCulture), size * 5 / 9, HorizontalAlignment.Right);
        (number.Position, number.Size) = (new Vector2(0, size * 0.24f), new Vector2(CustomMinimumSize.X + _edge, size * 0.8f));
        AddChild(number);
    }

    /// <summary>In the place of the effects for which there is no room.</summary>
    public EffectIcon(int more, int size) : this(size, new Vector2(size, size))
    {
        var number = Number($"+{more}", size * 3 / 4, HorizontalAlignment.Center);
        number.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(number);
    }

    private EffectIcon(int size, Vector2 field)
    {
        CustomMinimumSize = field;
        _edge = size / 16f;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Draw()
    {
        var side = CustomMinimumSize.Y;
        if (_head is not null) Outlined(_head, new Rect2(0, 0, side, side), new Rect2(0, 0, _head.GetWidth(), _head.GetWidth() * HeadHeight));
        if (_icon is not null) Outlined(_icon, new Rect2(CustomMinimumSize.X - side, 0, side, side), new Rect2(Vector2.Zero, _icon.GetSize()));

        void Outlined(Texture2D texture, Rect2 place, Rect2 part)
        {
            place = place.Grow(-_edge);
            // Keeps the shape of the part, and the head stands on the line of the icons.
            var height = Mathf.Min(place.Size.Y, place.Size.X * part.Size.Y / part.Size.X);
            place = new Rect2(place.Position.X, place.End.Y - height, place.Size.X, height);
            for (var i = 0; i < EdgePoints; i++)
                DrawTextureRectRegion(texture, place with { Position = place.Position + Vector2.FromAngle(Mathf.Tau * i / EdgePoints) * _edge }, part, UiColors.Night with { A = 1 });
            DrawTextureRectRegion(texture, place, part);
        }
    }

    /// <summary>A part of the drawing, so its size follows the icon and not the sizes of texts.</summary>
    private static Label Number(string text, int size, HorizontalAlignment align)
    {
        var number = HudStyle.Outlined(HudStyle.Text(size, align), NumberOutline);
        number.Text = text;
        return number;
    }

    /// <summary>As many effects as fit, and a number for the rest.</summary>
    public static IEnumerable<EffectIcon> Row(IReadOnlyList<PlayerEffect> effects, int size, float width)
    {
        var used = 0f;
        for (var i = 0; i < effects.Count; i++)
        {
            var needed = effects[i].Pawn is null ? size : size * 2;
            var rest = i == effects.Count - 1 ? 0 : Spacing.Small + size;
            if (used + needed + rest > width + 0.5f)
            {
                yield return new EffectIcon(effects.Count - i, size);
                yield break;
            }
            used += needed + Spacing.Small;
            yield return new EffectIcon(effects[i], size);
        }
    }
}

using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// A row above a pawn for each effect: its icon and the turns left. The effect that ends first is at the bottom, right above the pawn.
/// More rows are smaller, so that the pawn on the next tile stays visible, and there are never more than <see cref="MaxRows"/>.
/// </summary>
internal sealed partial class EffectCounter : Node3D
{
    public const int MaxRows = 3;

    private const float IconSize = 0.46f;
    private const float Gap = 0.02f;

    /// <summary>Size of a row when there are one, two and three of them.</summary>
    private static readonly float[] RowScales = [1, 0.8f, 0.68f];

    private static readonly StatusEffectId[] EffectsOnPawns =
        [StatusEffects.Stunned, StatusEffects.Shield, StatusEffects.Rage, StatusEffects.Poison, StatusEffects.Burning];

    /// <summary>Rows from the bottom.</summary>
    public IReadOnlyList<(StatusEffectId Effect, string Turns)> Shown { get; private set; } = [];

    /// <summary>Width in tiles.</summary>
    public float Width { get; private set; }

    /// <summary>Height of one row in tiles.</summary>
    public float RowHeight { get; private set; }

    public void Show(IReadOnlyDictionary<StatusEffectId, int> effects)
    {
        foreach (var part in GetChildren())
        {
            RemoveChild(part);
            part.QueueFree();
        }
        // The same order every time, also for effects that end together.
        Shown = [.. effects.OrderBy(effect => effect.Value).ThenBy(effect => effect.Key.Value, StringComparer.Ordinal)
            .Take(MaxRows).Select(effect => (effect.Key, effect.Value.ToString()))];
        Visible = Shown.Count > 0;
        if (!Visible) return;

        var scale = RowScales[Shown.Count - 1];
        var numbers = Shown.Select(row => Turns(row.Effect, row.Turns, scale)).ToList();
        var icon = IconSize * scale;
        var gap = Gap * scale;
        var numberWidth = numbers.Max(WidthOf);
        Width = icon + gap + numberWidth;
        RowHeight = icon + gap;

        for (var row = 0; row < numbers.Count; row++)
        {
            // The bottom of the lowest row stays where it is with a single effect.
            var middle = (icon - IconSize) / 2 + row * RowHeight;
            Add(Icon(Shown[row].Effect, icon), new Vector2((icon - Width) / 2, middle));
            Add(numbers[row], new Vector2((Width - numberWidth) / 2, middle));
        }
    }

    /// <summary>For <see cref="EffectLibrary.WarmUp"/>. All digits and icons, so that their pictures are ready too.</summary>
    public static Node3D CreateSample()
    {
        var sample = new Node3D();
        var digits = PawnPiece.Number(Vector3.Zero);
        (digits.Text, digits.Visible) = ("0123456789", true);
        sample.AddChild(digits);
        foreach (var effect in EffectsOnPawns) sample.AddChild(Icon(effect, IconSize));
        return sample;
    }

    /// <summary>Moved on the picture and not in the world, because the camera looks from above and would squeeze the rows.</summary>
    private void Add(Node3D part, Vector2 place)
    {
        if (part is Label3D label) label.Offset = place / label.PixelSize;
        else if (part is Sprite3D sprite) sprite.Offset = place / sprite.PixelSize;
        AddChild(part);
    }

    private static Label3D Turns(StatusEffectId effect, string turns, float scale)
    {
        var label = PawnPiece.Number(Vector3.Zero);
        (label.Text, label.Modulate, label.Visible) = (turns, Palette.Effect(effect), true);
        label.PixelSize *= scale;
        return label;
    }

    private static float WidthOf(Label3D label)
    {
        // A label in 3D takes its font from the theme of the project.
        var font = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
        return (font.GetStringSize(label.Text, fontSize: label.FontSize).X + label.OutlineSize / 2f) * label.PixelSize;
    }

    private static Sprite3D Icon(StatusEffectId effect, float size)
    {
        var texture = Look.Ui(UiNames.Effect(effect));
        return new Sprite3D
        {
            Texture = texture,
            PixelSize = size / texture.GetHeight(),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            RenderPriority = PawnPiece.NumberPriority,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
    }
}

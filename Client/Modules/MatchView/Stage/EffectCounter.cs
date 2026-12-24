using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// A row above a pawn for each effect: its icon and the turns left. The effect that ends first is at the bottom, right above the pawn.
/// More rows are smaller, so that the pawns around stay visible. From the fourth effect on there is a second column on the right.
/// </summary>
internal sealed partial class EffectCounter : Node3D
{
    public const int RowsInColumn = 3;

    private const float IconSize = 0.46f;
    private const float Gap = 0.02f;
    private const float ColumnGap = 0.05f;

    /// <summary>Size of a row by the number of effects. The last one is for all bigger numbers.</summary>
    private static readonly float[] RowScales = [1, 0.8f, 0.68f, 0.6f];

    private static readonly StatusEffectId[] EffectsOnPawns =
        [StatusEffects.Stunned, StatusEffects.Shield, StatusEffects.Rage, StatusEffects.Poison, StatusEffects.Burning];

    /// <summary>From the bottom of the first column to the top of the last one.</summary>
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
            .Select(effect => (effect.Key, effect.Value.ToString()))];
        Visible = Shown.Count > 0;
        if (!Visible) return;

        var scale = RowScales[Mathf.Min(Shown.Count, RowScales.Length) - 1];
        var numbers = Shown.Select(row => Turns(row.Effect, row.Turns, scale)).ToList();
        var icon = IconSize * scale;
        var gap = Gap * scale;
        var numberWidth = numbers.Max(WidthOf);
        var column = icon + gap + numberWidth;
        var columns = (Shown.Count + RowsInColumn - 1) / RowsInColumn;
        Width = columns * column + (columns - 1) * ColumnGap;
        RowHeight = icon + gap;

        for (var i = 0; i < numbers.Count; i++)
        {
            var left = -Width / 2 + i / RowsInColumn * (column + ColumnGap);
            // The bottom of the lowest row stays where it is with a single effect.
            var middle = (icon - IconSize) / 2 + i % RowsInColumn * RowHeight;
            Add(Icon(Shown[i].Effect, icon), new Vector2(left + icon / 2, middle));
            Add(numbers[i], new Vector2(left + column - numberWidth / 2, middle));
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

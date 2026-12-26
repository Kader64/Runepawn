using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// A row above a pawn for each effect: its icon and the turns left. An effect stronger than usual has its power on the icon, e.g. x3.
/// Effects without an end are at the bottom, right above the pawn, and then the one that ends first.
/// More rows are smaller, so that the pawns around stay visible. A full column is followed by another one on its right.
/// What the ability of the pawn has collected always has the lowest row of all, and after the number a smaller limit when there is one, e.g. 1/3.
/// Effects beyond <see cref="MaxShown"/> wait, unseen, until one of the shown ones is gone.
/// </summary>
internal sealed partial class EffectCounter : Node3D
{
    public const int RowsInColumn = 3;
    public const int MaxShown = 9;

    /// <summary>In the place of the turns of an effect that does not end by itself.</summary>
    public const string EndlessSign = "∞";
    /// <summary>In parts of a number. The font draws the sign as high as a small letter.</summary>
    private const float EndlessScale = 1.25f;
    private const string LimitSign = "/";
    /// <summary>Before the power of an effect.</summary>
    public const string PowerSign = "x";
    /// <summary>Of the limit, in parts of the number. It stands after the column of the numbers, so that all of them are below each other.</summary>
    private const float LimitScale = 0.6f;
    /// <summary>In parts of the number, because the edges of both may cover each other.</summary>
    private const float LimitOverlap = 0.14f;
    private const float IconSize = 0.46f;
    /// <summary>Of the power, in parts of the number of turns. It covers the lower edge of the icon.</summary>
    private const float PowerScale = 0.62f;
    /// <summary>From the middle of the icon to the middle of the power, in parts of the icon.</summary>
    private const float PowerDrop = 0.34f;
    private const float Gap = 0.02f;
    private const float ColumnGap = 0.08f;
    /// <summary>In tiles, so that the counters of pawns next to each other rarely meet.</summary>
    private const float MaxWidth = 1.4f;

    /// <summary>Size of a row by the number of effects in a single column, and then by the number of columns.</summary>
    private static readonly float[] RowScales = [1, 0.8f, 0.68f], ColumnScales = [1, 0.6f, 0.45f];

    private static readonly StatusEffectId[] EffectsOnPawns =
        [StatusEffects.Stunned, StatusEffects.Shield, StatusEffects.Bleeding, StatusEffects.Poison, StatusEffects.ExtraRoll, StatusEffects.Speed, StatusEffects.Slowed];

    /// <summary>From the bottom of the first column to the top of the last one.</summary>
    public IReadOnlyList<(StatusEffectId Effect, string Turns)> Shown { get; private set; } = [];

    /// <summary>The number in the lowest row, 0 without the row.</summary>
    public int Stacks { get; private set; }

    /// <summary>Width in tiles.</summary>
    public float Width { get; private set; }

    /// <summary>Height of one row in tiles.</summary>
    public float RowHeight { get; private set; }

    /// <param name="effects">Each kind once.</param>
    /// <param name="stacks">What the ability of the pawn has collected.</param>
    /// <param name="maxStacks"><c>null</c> without a limit.</param>
    public void Show(IReadOnlyList<StatusEffect> effects, int stacks = 0, int? maxStacks = null)
    {
        Stacks = stacks;
        foreach (var part in GetChildren())
        {
            RemoveChild(part);
            part.QueueFree();
        }
        var before = Shown.Select(row => row.Effect).ToHashSet();
        // The same order every time, also for effects that end together.
        var ordered = effects.OrderBy(effect => effect.TurnsLeft ?? 0).ThenBy(effect => effect.Id.Value, StringComparer.Ordinal).ToList();
        // A new effect does not push out one that is already seen.
        var places = ordered.OrderByDescending(effect => before.Contains(effect.Id)).Take(MaxShown - (stacks > 0 ? 1 : 0)).Select(effect => effect.Id).ToHashSet();
        var shown = ordered.Where(effect => places.Contains(effect.Id)).ToList();
        Shown = [.. shown.Select(effect => (effect.Id, effect.TurnsLeft?.ToString() ?? EndlessSign))];
        var rows = Shown.Zip(shown, (row, effect) => (Icon: UiNames.Effect(row.Effect), Number: Number(row.Turns, Palette.Effect(row.Effect)), effect.Power)).ToList();
        if (stacks > 0) rows.Insert(0, (UiNames.EffectStacks, Number(stacks.ToString(), UiColors.Cream), 1));
        Visible = rows.Count > 0;
        if (!Visible) return;

        var numbers = rows.Select(row => row.Number).ToList();
        var columns = (rows.Count + RowsInColumn - 1) / RowsInColumn;
        var numberWidth = numbers.Max(WidthOf);
        var limit = stacks > 0 && maxStacks is { } max ? Number(LimitSign + max, UiColors.Cream) : null;
        if (limit is not null) limit.PixelSize *= LimitScale;
        // After the number in the lowest row, which may be narrower than its column.
        var limitWidth = limit is null ? 0 : WidthOf(limit) - LimitOverlap * WidthOf(numbers[0]);
        var fullWidth = columns * (IconSize + Gap + numberWidth) + (columns - 1) * ColumnGap + limitWidth;
        // Numbers with two digits are wider.
        var scale = Mathf.Min(columns == 1 ? RowScales[rows.Count - 1] : ColumnScales[columns - 1], MaxWidth / fullWidth);

        foreach (var number in numbers) number.PixelSize *= scale;
        numberWidth *= scale;
        limitWidth *= scale;
        if (limit is not null) limit.PixelSize *= scale;
        var (icon, gap) = (IconSize * scale, Gap * scale);
        var column = icon + gap + numberWidth;
        Width = fullWidth * scale;
        RowHeight = icon + gap;

        for (var i = 0; i < numbers.Count; i++)
        {
            var left = -Width / 2 + i / RowsInColumn * (column + ColumnGap * scale);
            // The bottom of the lowest row stays where it is with a single effect.
            var middle = (icon - IconSize) / 2 + i % RowsInColumn * RowHeight;
            // Only the first column has the limit.
            if (i >= RowsInColumn) left += limitWidth;
            Add(Icon(rows[i].Icon, icon), new Vector2(left + icon / 2, middle));
            if (rows[i].Power > 1)
            {
                var power = Number(PowerSign + rows[i].Power, numbers[i].Modulate);
                power.PixelSize *= scale * PowerScale;
                // In front of its icon.
                (power.RenderPriority, power.OutlineRenderPriority) = (PawnPiece.NumberPriority + 2, PawnPiece.NumberPriority + 1);
                Add(power, new Vector2(left + icon / 2, middle - PowerDrop * icon));
            }
            Add(numbers[i], new Vector2(left + column - numberWidth / 2, middle));
            if (i == 0 && limit is not null)
            {
                var end = left + column - numberWidth / 2 + (0.5f - LimitOverlap) * WidthOf(numbers[0]);
                Add(limit, new Vector2(end + WidthOf(limit) / 2, middle));
            }
        }
    }

    /// <summary>For <see cref="EffectLibrary.WarmUp"/>. All digits and icons, so that their pictures are ready too.</summary>
    public static Node3D CreateSample()
    {
        var sample = new Node3D();
        var digits = PawnPiece.Number(Vector3.Zero);
        (digits.Text, digits.Visible) = ("0123456789" + LimitSign + PowerSign + EndlessSign, true);
        sample.AddChild(digits);
        foreach (var icon in EffectsOnPawns.Select(UiNames.Effect).Append(UiNames.EffectStacks)) sample.AddChild(Icon(icon, IconSize));
        return sample;
    }

    /// <summary>Moved on the picture and not in the world, because the camera looks from above and would squeeze the rows.</summary>
    private void Add(Node3D part, Vector2 place)
    {
        if (part is Label3D label) label.Offset = place / label.PixelSize;
        else if (part is Sprite3D sprite) sprite.Offset = place / sprite.PixelSize;
        AddChild(part);
    }

    private static Label3D Number(string text, Color color)
    {
        var label = PawnPiece.Number(Vector3.Zero);
        (label.Text, label.Modulate, label.Visible) = (text, color, true);
        if (text == EndlessSign) label.PixelSize *= EndlessScale;
        return label;
    }

    private static float WidthOf(Label3D label)
    {
        // A label in 3D takes its font from the theme of the project.
        var font = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
        return (font.GetStringSize(label.Text, fontSize: label.FontSize).X + label.OutlineSize / 2f) * label.PixelSize;
    }

    private static Sprite3D Icon(string name, float size)
    {
        // An effect from a newer server has no picture in this version, so only its turns are seen.
        var texture = ResourceLoader.Exists(AssetFolders.Ui + name) ? Look.Ui(name) : null;
        return new Sprite3D
        {
            Texture = texture,
            PixelSize = size / (texture?.GetHeight() ?? 100),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            RenderPriority = PawnPiece.NumberPriority,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
    }
}

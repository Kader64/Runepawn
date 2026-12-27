using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>A line with an arrow in its middle, below a text that has more to say. A touch unfolds the rest, the next one folds it again.</summary>
internal sealed partial class FoldLine : CardButton
{
    private const float LineHeight = 56, ArrowSize = 48, LineWidth = 4;
    private static readonly Color Line = UiColors.Amber with { A = 0.6f };

    private readonly TextureRect _arrow = Look.Picture(Look.Ui(UiNames.IconExpand), new Rect2(0, 0, ArrowSize, ArrowSize));
    private bool _isUnfolded;

    public FoldLine()
    {
        CustomMinimumSize = new Vector2(0, LineHeight);
        _arrow.PivotOffset = _arrow.Size / 2;
        AddChild(_arrow);
        Resized += () => _arrow.Position = (Size - _arrow.Size) / 2;
        Pressed += () => Toggled?.Invoke(IsUnfolded = !IsUnfolded);
    }

    public new event Action<bool>? Toggled;

    /// <summary>The arrow points up, where the text folds.</summary>
    public bool IsUnfolded
    {
        get => _isUnfolded;
        private set => (_isUnfolded, _arrow.RotationDegrees) = (value, value ? 180 : 0);
    }

    public override void _Draw()
    {
        var (middle, side) = (Size.Y / 2, (Size.X - ArrowSize) / 2 - Spacing.Label);
        DrawLine(new Vector2(0, middle), new Vector2(side, middle), Line, LineWidth);
        DrawLine(new Vector2(Size.X - side, middle), new Vector2(Size.X, middle), Line, LineWidth);
    }
}

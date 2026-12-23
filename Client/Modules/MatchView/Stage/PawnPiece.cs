using Godot;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>A pawn on the board with the counter of its most urgent effect.</summary>
internal sealed partial class PawnPiece : Node3D
{
    private readonly Label3D _counter = new()
    {
        Position = new Vector3(0.42f, 1.55f, 0.2f),
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        NoDepthTest = true,
        FontSize = 110,
        PixelSize = 0.006f,
        OutlineSize = 36,
        OutlineModulate = new Color("16330c"),
        Visible = false,
    };

    private readonly Dictionary<StatusEffectId, int> _effects = [];
    private readonly Node3D _model;

    public PawnPiece(PawnRef pawn, PawnTypeId type, bool own)
    {
        (Pawn, Type) = (pawn, type);
        _model = ModelLibrary.CreatePawn(type, Palette.Player(own));
        AddChild(_model);
        AddChild(_counter);
    }

    public PawnRef Pawn { get; }
    public PawnTypeId Type { get; }
    public PawnLocation Location { get; set; }

    /// <summary>Middle of the pawn, where a finger is expected.</summary>
    public Vector3 TouchPoint => GlobalPosition + Vector3.Up * 0.6f;

    public void Face(Vector3 direction)
    {
        if (direction.LengthSquared() > 0.001f) _model.Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Z), 0);
    }

    /// <summary>At rest every pawn looks at the player, so its head can be recognized.</summary>
    public void FacePlayer() => Face(Vector3.Back);

    /// <param name="turnsLeft"><c>null</c> removes the effect.</param>
    public void SetEffect(StatusEffectId effect, int? turnsLeft)
    {
        if (turnsLeft is { } turns) _effects[effect] = turns;
        else _effects.Remove(effect);
        ShowCounter();
    }

    public void ClearEffects()
    {
        _effects.Clear();
        ShowCounter();
    }

    private void ShowCounter()
    {
        _counter.Visible = _effects.Count > 0;
        if (_effects.Count == 0) return;
        var (effect, turns) = _effects.MinBy(entry => entry.Value);
        _counter.Text = turns.ToString();
        _counter.Modulate = Palette.Effect(effect);
    }
}

using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>A pawn on the board with the loops of its effects, the counter of its most urgent effect on the right and what its ability has collected on the left.</summary>
internal sealed partial class PawnPiece : Node3D
{
    private readonly Label3D _counter = Number(new Vector3(0.42f, 1.55f, 0.2f));
    private readonly Label3D _stacks = Number(new Vector3(-0.42f, 1.55f, 0.2f));
    private readonly Dictionary<StatusEffectId, int> _effects = [];
    /// <summary>The scenes around the pawn, only for effects that have one.</summary>
    private readonly Dictionary<StatusEffectId, Node3D> _loops = [];
    private readonly Node3D _model;

    public PawnPiece(PawnRef pawn, PawnTypeId type, Color owner)
    {
        (Pawn, Type) = (pawn, type);
        _model = ModelLibrary.CreatePawn(type, owner);
        AddChild(_model);
        AddChild(_counter);
        AddChild(_stacks);
        _stacks.Modulate = UiColors.Cream;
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
        ShowLoop(effect);
        ShowCounter();
    }

    /// <summary>Exactly these effects. A loop that already plays goes on.</summary>
    public void ShowEffects(IReadOnlyList<StatusEffect> effects)
    {
        foreach (var gone in _effects.Keys.Except(effects.Select(effect => effect.Id)).ToList()) SetEffect(gone, null);
        foreach (var effect in effects) SetEffect(effect.Id, effect.TurnsLeft);
    }

    public void ClearEffects() => ShowEffects([]);

    public void SetStacks(int stacks)
    {
        _stacks.Visible = stacks > 0;
        _stacks.Text = stacks.ToString();
    }

    /// <summary>For <see cref="EffectLibrary.WarmUp"/>. All digits, so that their pictures are ready too.</summary>
    public static Node3D CreateSampleCounter()
    {
        var counter = Number(Vector3.Zero);
        (counter.Text, counter.Visible) = ("0123456789", true);
        return counter;
    }

    private static Label3D Number(Vector3 position) => new()
    {
        Position = position,
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        NoDepthTest = true,
        FontSize = 110,
        PixelSize = 0.006f,
        OutlineSize = 36,
        OutlineModulate = UiColors.Night,
        Visible = false,
    };

    private void ShowLoop(StatusEffectId effect)
    {
        var isOn = _effects.ContainsKey(effect);
        if (isOn == _loops.ContainsKey(effect)) return;
        if (!isOn)
        {
            _loops.Remove(effect, out var ended);
            ended!.QueueFree();
        }
        else if (EffectNames.StatusLoops.Contains(effect) && EffectLibrary.CreateLoop(EffectNames.Status(effect)) is { } loop)
        {
            _loops[effect] = loop;
            AddChild(loop);
        }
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

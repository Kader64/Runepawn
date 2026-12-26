using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>A pawn on the board with the loops of its effects and above it the counter of its effects and of what its ability has collected.</summary>
internal sealed partial class PawnPiece : Node3D
{
    /// <summary>Order among transparent things.</summary>
    public const int NumberPriority = 10;

    private readonly EffectCounter _counter = new() { Position = new Vector3(0, 1.98f, 0.2f) };
    private int _stacks;
    private readonly Dictionary<StatusEffectId, StatusEffect> _effects = [];
    /// <summary>The scenes around the pawn, only for effects that have one.</summary>
    private readonly Dictionary<StatusEffectId, Node3D> _loops = [];
    private readonly Node3D _model;

    public PawnPiece(PawnRef pawn, PawnTypeId type, Color owner)
    {
        (Pawn, Type) = (pawn, type);
        _model = Models.CreatePawn(type, owner);
        AddChild(_model);
        AddChild(_counter);
    }

    public PawnRef Pawn { get; }
    public PawnTypeId Type { get; }
    public PawnLocation Location
    {
        get;
        set
        {
            var wasHome = field.Zone == PawnZone.Home;
            field = value;
            if (wasHome != (value.Zone == PawnZone.Home)) ShowCounter();
        }
    }
    /// <summary>The same during the whole match. <c>null</c> without a limit.</summary>
    public int? MaxStacks { get; set; }

    /// <summary>Middle of the pawn, where a finger is expected.</summary>
    public Vector3 TouchPoint => GlobalPosition + Vector3.Up * 0.6f;

    public void Face(Vector3 direction)
    {
        if (direction.LengthSquared() > 0.001f) _model.Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Z), 0);
    }

    /// <summary>At rest every pawn looks at the player, so its head can be recognized.</summary>
    public void FacePlayer() => Face(Vector3.Back);

    public void SetEffect(StatusEffect effect)
    {
        _effects[effect.Id] = effect;
        ShowLoop(effect.Id);
        ShowCounter();
    }

    public void CountEffect(StatusEffectId effect, int turnsLeft)
    {
        if (!_effects.TryGetValue(effect, out var counted)) return;
        _effects[effect] = counted with { TurnsLeft = turnsLeft };
        ShowCounter();
    }

    public void RemoveEffect(StatusEffectId effect)
    {
        _effects.Remove(effect);
        ShowLoop(effect);
        ShowCounter();
    }

    /// <summary>Exactly these effects. A loop that already plays goes on.</summary>
    public void ShowEffects(IReadOnlyList<StatusEffect> effects)
    {
        foreach (var gone in _effects.Keys.Except(effects.Select(effect => effect.Id)).ToList()) RemoveEffect(gone);
        foreach (var effect in effects) SetEffect(effect);
    }

    public void ClearEffects() => ShowEffects([]);

    public void SetStacks(int stacks)
    {
        if (stacks == _stacks) return;
        _stacks = stacks;
        ShowCounter();
    }

    /// <summary>A number that is always in front and faces the camera.</summary>
    public static Label3D Number(Vector3 position) => new()
    {
        Position = position,
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        NoDepthTest = true,
        FontSize = 110,
        PixelSize = 0.006f,
        OutlineSize = 36,
        OutlineModulate = UiColors.Night,
        // Above the transparent loops of the effects, e.g. the bubble of a shield.
        RenderPriority = NumberPriority,
        OutlineRenderPriority = NumberPriority - 1,
        Visible = false,
    };

    /// <summary>Nothing happens to a pawn in home anymore, so nothing is counted above it.</summary>
    private void ShowCounter()
    {
        if (Location.Zone == PawnZone.Home) _counter.Show([]);
        else _counter.Show([.. _effects.Values], _stacks, MaxStacks);
    }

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
}

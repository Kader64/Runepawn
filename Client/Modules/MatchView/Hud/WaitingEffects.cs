using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Icons of the effects that wait for the next pawn that a player moves. Takes no space without any.</summary>
internal sealed partial class WaitingEffects : HBoxContainer
{
    private readonly int _size;
    private IReadOnlyList<StatusEffectId> _shown = [];

    public WaitingEffects(int size)
    {
        _size = size;
        Visible = false;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        HudStyle.Spaced(this, Spacing.Small);
    }

    public IReadOnlyList<StatusEffectId> Shown => _shown;

    public void Show(IReadOnlyList<StatusEffectId> effects)
    {
        if (effects.SequenceEqual(_shown)) return;
        _shown = effects;
        foreach (var icon in GetChildren())
        {
            RemoveChild(icon);
            icon.QueueFree();
        }
        foreach (var effect in effects) AddChild(Look.Symbol(Look.Ui(UiNames.Effect(effect)), new Vector2(_size, _size)));
        Visible = effects.Count > 0;
    }
}

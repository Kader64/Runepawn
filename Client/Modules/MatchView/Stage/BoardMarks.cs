using Godot;
using Runepawn.Client.MatchView.Logic;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>Pulsing marks on the tiles: pawns that can move, where they would stand, and targets. Also what the pawns of all players left on the board.</summary>
internal sealed partial class BoardMarks : Node3D
{
    private readonly Node3D _marks = new();
    private readonly TorusMesh _ring = new() { InnerRadius = 0.43f, OuterRadius = 0.6f, Rings = 32, RingSegments = 6 };
    private readonly CylinderMesh _disc = new() { TopRadius = 0.3f, BottomRadius = 0.3f, Height = 0.04f, RadialSegments = 28, Rings = 1 };
    private readonly Dictionary<Color, StandardMaterial3D> _glows = [];
    private readonly Dictionary<int, (Node3D Shape, BoardObjectKind Kind, Color Owner)> _objects = [];
    private double _time;

    public override void _Ready()
    {
        AddChild(_marks);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var size = 1 + 0.07f * Mathf.Sin((float)_time * 5);
        foreach (var mark in _marks.GetChildren().Cast<Node3D>()) mark.Scale = new Vector3(size, 1, size);
    }

    public void Clear()
    {
        foreach (var mark in _marks.GetChildren()) mark.QueueFree();
    }

    public void AddRing(Vector3 position, Color color) => AddMark(position, _ring, color);

    public void AddDisc(Vector3 position, Color color) => AddMark(position, _disc, DiscColor(color));

    private static Color DiscColor(Color color) => color with { A = 0.85f };

    /// <summary>For <see cref="EffectLibrary.WarmUp"/>.</summary>
    public Node3D CreateSampleRing() => Mark(_ring, Vector3.Zero, Palette.Move);

    /// <inheritdoc cref="CreateSampleRing"/>
    public Node3D CreateSampleDisc() => Mark(_disc, Vector3.Zero, DiscColor(Palette.Move));

    /// <param name="owner">Colour of the player who left it there.</param>
    /// <returns>The new model, <c>null</c> when the same thing already lies there.</returns>
    public Node3D? PutObject(BoardObjectKind kind, int trackIndex, Vector3 position, Color owner)
    {
        if (_objects.TryGetValue(trackIndex, out var old) && (old.Kind, old.Owner) == (kind, owner)) return null;
        TakeObject(trackIndex)?.QueueFree();

        var shape = ModelLibrary.CreateObject(kind, owner);
        shape.Position = position;
        _objects[trackIndex] = (shape, kind, owner);
        AddChild(shape);
        return shape;
    }

    /// <summary>The tile is empty from now on. The caller frees the model.</summary>
    public Node3D? TakeObject(int trackIndex) => _objects.Remove(trackIndex, out var old) ? old.Shape : null;

    /// <summary>Track tiles with something on them.</summary>
    public IReadOnlyCollection<int> Objects => [.. _objects.Keys];

    private void AddMark(Vector3 position, Mesh mesh, Color color) => _marks.AddChild(Mark(mesh, position + Vector3.Up * 0.05f, color));

    private MeshInstance3D Mark(Mesh mesh, Vector3 position, Color color) => new()
    {
        Mesh = mesh,
        MaterialOverride = Glow(color),
        Position = position,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    /// <summary>The marks change after every tap, so each color is created only once.</summary>
    private StandardMaterial3D Glow(Color color)
    {
        if (_glows.TryGetValue(color, out var glow)) return glow;
        return _glows[color] = new StandardMaterial3D
        {
            AlbedoColor = color,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = color.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
        };
    }
}

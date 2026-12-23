using Godot;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>Pulsing marks on the tiles: pawns that can move, where they would stand, and targets. Also the player's traps.</summary>
internal sealed partial class BoardMarks : Node3D
{
    private readonly Node3D _marks = new();
    private readonly Node3D _arrows = new();
    private readonly TorusMesh _ring = new() { InnerRadius = 0.43f, OuterRadius = 0.6f, Rings = 32, RingSegments = 6 };
    private readonly CylinderMesh _disc = new() { TopRadius = 0.3f, BottomRadius = 0.3f, Height = 0.04f, RadialSegments = 28, Rings = 1 };
    private readonly CylinderMesh _arrow = new() { TopRadius = 0.24f, BottomRadius = 0, Height = 0.4f, RadialSegments = 4, Rings = 1 };
    private readonly Dictionary<Color, StandardMaterial3D> _glows = [];
    private readonly Dictionary<int, Node3D> _traps = [];
    private double _time;

    public override void _Ready()
    {
        AddChild(_marks);
        AddChild(_arrows);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var size = 1 + 0.07f * Mathf.Sin((float)_time * 5);
        foreach (var mark in _marks.GetChildren().Cast<Node3D>()) mark.Scale = new Vector3(size, 1, size);
        _arrows.Position = Vector3.Up * (0.15f * Mathf.Abs(Mathf.Sin((float)_time * 4)));
    }

    public void Clear()
    {
        foreach (var mark in _marks.GetChildren().Concat(_arrows.GetChildren())) mark.QueueFree();
    }

    public void AddRing(Vector3 position, Color color) => AddMark(position, _ring, color);

    public void AddDisc(Vector3 position, Color color) => AddMark(position, _disc, color with { A = 0.85f });

    /// <summary>A bouncing arrow over a pawn that can move.</summary>
    public void AddArrow(Vector3 position, Color color) => _arrows.AddChild(Mark(_arrow, position + Vector3.Up * 2.05f, color));

    public void SetTrap(int trackIndex, Vector3 position, bool visible)
    {
        if (_traps.Remove(trackIndex, out var old)) old.QueueFree();
        if (!visible) return;

        var trap = new Node3D { Position = position };
        trap.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.26f, OuterRadius = 0.36f, Rings = 24, RingSegments = 6, Material = Metal() },
            Position = new Vector3(0, 0.04f, 0),
        });
        for (var i = 0; i < 8; i++)
        {
            var angle = Mathf.Tau * i / 8;
            trap.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0, BottomRadius = 0.05f, Height = 0.2f, RadialSegments = 6, Rings = 1, Material = Metal() },
                Position = new Vector3(Mathf.Sin(angle) * 0.31f, 0.12f, Mathf.Cos(angle) * 0.31f),
            });
        }
        _traps[trackIndex] = trap;
        AddChild(trap);
    }

    public IReadOnlyCollection<int> Traps => [.. _traps.Keys];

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

    private static StandardMaterial3D Metal() => new() { AlbedoColor = new Color("59606e"), Metallic = 0.6f, Roughness = 0.4f };
}

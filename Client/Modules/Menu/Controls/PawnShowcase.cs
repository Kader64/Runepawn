using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Menu;

/// <summary>
/// The player's four pawns on a rune stone. Uses the 3D models when the project has them
/// and simple pawn shapes until then. The 3D view is rendered only when the pawns or the size change.
/// </summary>
internal sealed partial class PawnShowcase : Control
{
    private const int Places = 4;

    private static readonly Color StoneTop = new("6f5a94");
    private static readonly Color StoneSide = new("33234f");
    private static readonly Color Lit = new("ffb36b");
    private static readonly Color Figure = new("faeed6");

    /// <summary>Back row outside, front row inside. X in parts of the width, Y from the stone's center.</summary>
    private static readonly Vector2[] Spots = [new(-0.17f, 0.1f), new(0.17f, 0.1f), new(-0.34f, -0.25f), new(0.34f, -0.25f)];

    private readonly SubViewport _view = new() { TransparentBg = true, OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X };
    private readonly Node3D _stage = new();
    private IReadOnlyList<PawnTypeId> _pawns = [];
    private bool _hasModels;

    public override void _Ready()
    {
        var container = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        container.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(container);
        container.AddChild(_view);
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        _view.AddChild(_stage);

        var camera = new Camera3D { Fov = 30, Position = new Vector3(0, 2.6f, 6.2f) };
        _view.AddChild(camera);
        camera.LookAt(new Vector3(0, 0.72f, 0));
        _view.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-45, 35, 0), LightEnergy = 1.3f });
        _view.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-15, -140, 0), LightEnergy = 0.8f, LightColor = Lit,
        });
        _view.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("b9a6e0"),
                AmbientLightEnergy = 0.7f,
            },
        });
        Resized += Render;
    }

    public void ShowPawns(IReadOnlyList<PawnTypeId> pawns)
    {
        if (_pawns.SequenceEqual(pawns)) return;
        _pawns = [.. pawns];

        foreach (var old in _stage.GetChildren()) old.QueueFree();
        var models = _pawns.Take(Places).Select(CreateModel).ToList();
        _hasModels = models.Count > 0 && models.All(model => model is not null);
        for (var i = 0; i < models.Count; i++)
        {
            if (models[i] is not { } model) continue;
            if (!_hasModels)
            {
                model.Free();
                continue;
            }
            var front = i < 2;
            model.Position = new Vector3((i % 2 == 0 ? -1 : 1) * (front ? 0.75f : 1.75f), 0, front ? 0.6f : -0.7f);
            model.RotationDegrees = new Vector3(0, i % 2 == 0 ? 15 : -15, 0);
            _stage.AddChild(model);
        }
        Render();
        QueueRedraw();
    }

    public override void _Draw()
    {
        var center = new Vector2(Size.X / 2, Size.Y * 0.74f);
        var radius = Math.Min(Size.X * 0.46f, Size.Y * 0.75f);
        // A circle seen from the side.
        DrawSetTransform(center, 0, new Vector2(1, 0.36f));
        DrawCircle(new Vector2(0, radius * 0.2f), radius, StoneSide, antialiased: true);
        DrawCircle(Vector2.Zero, radius, StoneTop, antialiased: true);
        DrawArc(Vector2.Zero, radius * 0.74f, 0, Mathf.Tau, 64, StoneSide, radius * 0.015f, antialiased: true);
        for (var i = 0; i < Runes.Count; i++)
            Runes.Draw(this, i, Vector2.Up.Rotated(Mathf.Tau * (i + 0.5f) / Runes.Count) * radius * 0.86f, radius * 0.07f, Lit, radius * 0.02f);
        DrawSetTransform(Vector2.Zero);

        if (_hasModels) return;
        for (var i = Places - 1; i >= 0; i--)
            DrawFigure(center + new Vector2(Spots[i].X * radius * 2, Spots[i].Y * radius * 0.36f), radius * (i < 2 ? 0.27f : 0.23f));
    }

    private void DrawFigure(Vector2 foot, float size)
    {
        DrawSetTransform(foot, 0, new Vector2(1, 0.35f));
        DrawCircle(Vector2.Zero, size * 0.72f, StoneSide with { A = 0.6f }, antialiased: true);
        DrawCircle(new Vector2(0, -size * 0.1f), size * 0.6f, Figure, antialiased: true);
        DrawSetTransform(foot);
        DrawColoredPolygon([new(-size * 0.6f, -size * 0.04f), new(-size * 0.42f, -size * 0.4f), new(-size * 0.22f, -size * 1.4f),
            new(size * 0.22f, -size * 1.4f), new(size * 0.42f, -size * 0.4f), new(size * 0.6f, -size * 0.04f)], Figure);
        DrawCircle(new Vector2(0, -size * 1.65f), size * 0.45f, Figure, antialiased: true);
        DrawSetTransform(Vector2.Zero);
    }

    private static Node3D? CreateModel(PawnTypeId pawn)
    {
        var (basePath, headPath) = (PathOf(ModelNames.PawnBase), PathOf(ModelNames.PawnHead(pawn)));
        if (!ResourceLoader.Exists(basePath) || !ResourceLoader.Exists(headPath)) return null;

        var model = GD.Load<PackedScene>(basePath).Instantiate<Node3D>();
        if (model.FindChild(ModelNames.HeadSocket, owned: false) is Node3D socket)
            socket.AddChild(GD.Load<PackedScene>(headPath).Instantiate());
        return model;

        static string PathOf(string name) => $"{AssetFolders.Models}{name}.glb";
    }

    private void Render()
    {
        if (_hasModels) _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
}

using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Menu;

/// <summary>
/// The player's four pawns on the stone podium. The podium is a picture and the pawns are 3D models seen by the same camera,
/// so both always keep the ratio of the picture. Rendered only when the pawns or the size change.
/// </summary>
internal sealed partial class PawnShowcase : Control
{
    private const float Ratio = 1080f / 900;
    private const float PawnScale = 1.12f;

    /// <summary>Front row first. Position on the podium and the turn towards its middle.</summary>
    private static readonly (Vector2 Position, float Turn)[] Spots =
        [(new(-0.72f, 0.75f), 0.18f), (new(0.72f, 0.75f), -0.18f), (new(-1.45f, -0.55f), 0.25f), (new(1.45f, -0.55f), -0.25f)];

    /// <summary>Pawns shown before the player has a loadout.</summary>
    public static readonly IReadOnlyList<PawnTypeId> Welcome = [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Jester, PawnTypes.Assassin];

    private readonly AspectRatioContainer _frame = new() { Ratio = Ratio, MouseFilter = MouseFilterEnum.Ignore };
    private readonly SubViewport _view = new()
    {
        TransparentBg = true,
        OwnWorld3D = true,
        Msaa3D = Viewport.Msaa.Msaa4X,
        RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
    };
    private readonly Node3D _stage = new();
    private readonly Camera3D _camera = new() { Fov = 15.6f, Position = new Vector3(0, 5.9f, 16.6f) };
    private readonly Control _shadows = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly GradientTexture2D _shadow = new()
    {
        Gradient = new Gradient { Colors = [new Color(0.1f, 0.06f, 0.2f, 0.6f), new Color(0.1f, 0.06f, 0.2f, 0)], Offsets = [0.4f, 1] },
        Width = 128,
        Height = 128,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1, 0.5f),
    };
    private IReadOnlyList<PawnTypeId> _pawns = [];

    public override void _Ready()
    {
        _frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_frame);
        _frame.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>(AssetFolders.Ui + UiNames.Podium),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        _shadows.Draw += DrawShadows;
        _frame.AddChild(_shadows);
        var container = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        _frame.AddChild(container);
        container.AddChild(_view);
        container.Resized += Render;

        _view.AddChild(_stage);
        _view.AddChild(_camera);
        _camera.LookAt(new Vector3(0, 0.45f, 0));
        _view.AddChild(Light(new Vector3(-6, 14, 9), new Color("fff1dc"), 1.15f));
        _view.AddChild(Light(new Vector3(5, 3, -8), new Color("ffb36b"), 0.6f));
        _view.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("e6def2"),
                AmbientLightEnergy = 2.2f,
            },
        });
    }

    public void ShowPawns(IReadOnlyList<PawnTypeId> pawns)
    {
        if (_pawns.SequenceEqual(pawns)) return;
        _pawns = [.. pawns];

        foreach (var old in _stage.GetChildren()) old.QueueFree();
        foreach (var (pawn, spot) in _pawns.Zip(Spots))
        {
            if (CreateModel(pawn) is not { } model) continue;
            model.Position = new Vector3(spot.Position.X, 0, spot.Position.Y);
            model.Rotation = new Vector3(0, spot.Turn, 0);
            model.Scale = Vector3.One * PawnScale;
            _stage.AddChild(model);
        }
        Render();
    }

    /// <summary>A pawn whose head has no model yet is shown without it.</summary>
    private static Node3D? CreateModel(PawnTypeId pawn)
    {
        if (Load(ModelNames.PawnBase) is not { } model) return null;
        if (Load(ModelNames.PawnHead(pawn)) is { } head)
            (model.FindChild(ModelNames.HeadSocket, owned: false) ?? model).AddChild(head);
        return model;
    }

    private static Node3D? Load(string name)
    {
        var path = $"{AssetFolders.Models}{name}.glb";
        return ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path).Instantiate<Node3D>() : null;
    }

    private static DirectionalLight3D Light(Vector3 from, Color color, float energy) => new()
    {
        Basis = Basis.LookingAt(-from),
        LightColor = color,
        LightEnergy = energy,
    };

    /// <summary>
    /// Soft spots under the pawns, because the podium is a picture and cannot receive real shadows.
    /// They are 2D, because the 3D view has too few levels of transparency on phones.
    /// </summary>
    private void DrawShadows()
    {
        var width = _shadows.Size.X * 0.27f;
        foreach (var (position, _) in Spots.Take(_pawns.Count))
        {
            var foot = _camera.UnprojectPosition(new Vector3(position.X + 0.12f, 0, position.Y));
            var size = new Vector2(width, width * 0.42f);
            _shadows.DrawTextureRect(_shadow, new Rect2(foot - size / 2, size), tile: false);
        }
    }

    private void Render()
    {
        if (_pawns.Count == 0) return;
        SetProcess(true);
        _shadows.QueueRedraw();
    }

    /// <summary>
    /// The frame that adds the camera and the pawns can still draw them at the origin, so the picture is taken in the next one.
    /// </summary>
    public override void _Process(double delta)
    {
        SetProcess(false);
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
}

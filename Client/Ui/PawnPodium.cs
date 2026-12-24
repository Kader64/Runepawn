using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Ui;

/// <summary>
/// Four pawns on the stone podium. The podium is a picture and the pawns are 3D models seen by the same camera, so both
/// always keep the ratio of the picture. Rendered only when the pawns or the size change.
/// </summary>
internal sealed partial class PawnPodium : AspectRatioContainer
{
    private const float PawnScale = 1.12f;

    /// <summary>Front row first. Position on the podium and the turn towards its middle.</summary>
    private static readonly (Vector2 Position, float Turn)[] Spots =
        [(new(-0.72f, 0.75f), 0.18f), (new(0.72f, 0.75f), -0.18f), (new(-1.45f, -0.55f), 0.25f), (new(1.45f, -0.55f), -0.25f)];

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
        Gradient = new Gradient { Colors = [UiColors.Night with { A = 0.6f }, UiColors.Night with { A = 0 }], Offsets = [0.4f, 1] },
        Width = 128,
        Height = 128,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1, 0.5f),
    };
    private IReadOnlyList<PawnTypeId> _pawns = [];
    private Color? _color;

    public override void _Ready()
    {
        Ratio = 1080f / 900;
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>(AssetFolders.Ui + UiNames.Podium),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        _shadows.Draw += DrawShadows;
        AddChild(_shadows);
        var container = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(container);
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

    /// <param name="color">Color of the player. Without it the pawns keep the color of the model.</param>
    public void ShowPawns(IEnumerable<PawnTypeId> pawns, Color? color = null)
    {
        PawnTypeId[] shown = [.. pawns.Take(Spots.Length)];
        if (_color == color && _pawns.SequenceEqual(shown)) return;
        (_pawns, _color) = (shown, color);

        foreach (var old in _stage.GetChildren()) old.QueueFree();
        foreach (var (type, spot) in _pawns.Zip(Spots))
        {
            var pawn = Models.CreatePawn(type, color);
            pawn.Position = new Vector3(spot.Position.X, 0, spot.Position.Y);
            pawn.Rotation = new Vector3(0, spot.Turn, 0);
            pawn.Scale = Vector3.One * PawnScale;
            _stage.AddChild(pawn);
        }
        Render();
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

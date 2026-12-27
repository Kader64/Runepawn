using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Ui;

/// <summary>
/// Four pawns on the stone podium. The podium is a picture and the pawns are 3D models seen by the same camera, so both
/// always keep the ratio of the picture. Rendered only when the pawns or the size change, and while the pawns jump.
/// </summary>
internal sealed partial class PawnPodium : AspectRatioContainer
{
    private const float PawnScale = 1.12f;
    /// <summary>The jump onto the podium: its height, one jump, and how much later the next pawn starts, in seconds.</summary>
    private const float JumpHeight = 2.2f, JumpSeconds = 0.32f, NextJump = 0.09f;
    /// <summary>Of the whole time of all jumps.</summary>
    public const float AllJumpsSeconds = JumpSeconds + 3 * NextJump;
    /// <summary>A pawn is flat for a moment when it lands. A part of its height, and a part of the jump.</summary>
    private const float Squash = 0.14f, Landing = 0.7f;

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
    private readonly Motion _motion = new();
    private readonly List<Node3D> _pieces = [];
    /// <summary>How much each pawn is there, for its shadow.</summary>
    private readonly float[] _landed = [1, 1, 1, 1];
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
        AddChild(_motion);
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
        _motion.Finish();

        foreach (var old in _stage.GetChildren()) old.QueueFree();
        _pieces.Clear();
        foreach (var (type, spot) in _pawns.Zip(Spots))
        {
            var pawn = Models.CreatePawn(type, color);
            pawn.Position = new Vector3(spot.Position.X, 0, spot.Position.Y);
            pawn.Rotation = new Vector3(0, spot.Turn, 0);
            pawn.Scale = Vector3.One * PawnScale;
            _stage.AddChild(pawn);
            _pieces.Add(pawn);
        }
        Render();
    }

    /// <summary>The pawns jump onto the podium one after another. Until then it is empty.</summary>
    /// <param name="wait">Seconds before the first one.</param>
    public void JumpIn(float wait)
    {
        var seconds = wait + AllJumpsSeconds;
        _motion.Play(seconds, t =>
        {
            for (var i = 0; i < _pieces.Count; i++) Place(i, Motion.Part(t * seconds, wait + i * NextJump, wait + i * NextJump + JumpSeconds));
            Render();
        });
    }

    /// <param name="progress">Of the jump: up in the air at 0, on the podium from <see cref="Landing"/> on.</param>
    private void Place(int index, float progress)
    {
        var piece = _pieces[index];
        var fall = Motion.Part(progress, 0, Landing);
        var flat = Squash * Motion.Bump(Motion.Part(progress, Landing, 1));
        piece.Visible = progress > 0;
        piece.Position = piece.Position with { Y = JumpHeight * (1 - fall * fall) };
        piece.Scale = new Vector3(1 + flat, 1 - flat, 1 + flat) * PawnScale;
        _landed[index] = progress > 0 ? fall * fall : 0;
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
        foreach (var ((position, _), landed) in Spots.Take(_pawns.Count).Zip(_landed))
        {
            var foot = _camera.UnprojectPosition(new Vector3(position.X + 0.12f, 0, position.Y));
            var size = new Vector2(width, width * 0.42f);
            _shadows.DrawTextureRect(_shadow, new Rect2(foot - size / 2, size), tile: false, Colors.White with { A = landed });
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

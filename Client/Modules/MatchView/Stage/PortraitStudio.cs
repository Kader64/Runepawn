using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>Takes pictures of the 3D models for the panels, so a new pawn needs no picture of its own.</summary>
internal sealed partial class PortraitStudio : Node
{
    /// <param name="Look">Height the camera looks at.</param>
    /// <param name="Visible">Units of height in the picture.</param>
    /// <param name="Pitch">How much from above, in radians.</param>
    private sealed record Shot(Vector2I Size, float Look, float Visible, float Pitch);

    // The same view of a pawn as on the other screens, see Assets/Ui/README.md.
    private static readonly Shot PawnShot = new(new(360, 456), 0.95f, 2.3f, 0.18f);
    private static readonly Shot CommanderShot = new(new(360, 456), 1.55f, 2.9f, 0.12f);
    private static readonly Shot DieShot = new(new(256, 256), 0, 1.75f, 0.95f);

    private const float Fov = 18;

    private readonly Dictionary<(object Model, bool Own), Texture2D> _portraits = [];

    public Texture2D Pawn(PawnTypeId type, bool own) => Get(type, own, PawnShot, () => ModelLibrary.CreatePawn(type, Palette.Player(own)));

    public Texture2D Commander(CommanderId commander, bool own) =>
        Get(commander, own, CommanderShot, () => ModelLibrary.CreateCommander(commander, Palette.Player(own)));

    public Texture2D Die(int value) => Get(value, true, DieShot, () =>
    {
        var die = new Node3D { Quaternion = DiceFaces.Rotation(value) };
        die.AddChild(ModelLibrary.CreateDice());
        return die;
    });

    private Texture2D Get(object model, bool own, Shot shot, Func<Node3D> create) =>
        _portraits.TryGetValue((model, own), out var portrait) ? portrait : _portraits[(model, own)] = Photograph(create(), shot);

    private ViewportTexture Photograph(Node3D model, Shot shot)
    {
        var viewport = new SubViewport
        {
            Size = shot.Size,
            OwnWorld3D = true,
            TransparentBg = true,
            Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
        };
        viewport.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Colors.White,
                AmbientLightEnergy = 0.7f,
            },
        });
        viewport.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-40, 30, 0), LightEnergy = 1.2f });
        viewport.AddChild(model);

        var distance = shot.Visible / 2 / Mathf.Tan(Mathf.DegToRad(Fov) / 2);
        var direction = new Basis(Vector3.Right, -shot.Pitch);
        viewport.AddChild(new Camera3D
        {
            Transform = new Transform3D(direction, new Vector3(0, shot.Look, 0) + direction * new Vector3(0, 0, distance)),
            Fov = Fov,
            Current = true,
        });
        AddChild(viewport);
        return viewport.GetTexture();
    }
}

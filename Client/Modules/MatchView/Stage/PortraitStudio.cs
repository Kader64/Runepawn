using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// Pictures of pawns for the panels. Uses the icon from the contracts when it exists, otherwise takes a photo of the 3D model.
/// </summary>
internal sealed partial class PortraitStudio : Node
{
    /// <summary>Camera height that puts the face in the middle.</summary>
    private const float PawnFace = 1.45f;
    private const float CommanderFace = 2.1f;

    private readonly Dictionary<(string Name, bool Own), Texture2D> _portraits = [];

    public Texture2D Pawn(PawnTypeId type, bool own) => Get(IconNames.Pawn(type), own, () => Photograph(ModelLibrary.CreatePawn(type, Palette.Player(own)), PawnFace));

    public Texture2D Commander(CommanderId commander, bool own) =>
        Get(IconNames.Commander(commander), own, () => Photograph(ModelLibrary.CreateCommander(commander, Palette.Player(own)), CommanderFace));

    /// <summary><c>null</c> when there is no icon.</summary>
    public static Texture2D? Ability(AbilityId ability) => Icon(IconNames.Ability(ability));

    private Texture2D Get(string icon, bool own, Func<Texture2D> photograph) =>
        _portraits.TryGetValue((icon, own), out var portrait) ? portrait : _portraits[(icon, own)] = Icon(icon) ?? photograph();

    private static Texture2D? Icon(string name) => new[] { "png", "svg", "webp" }
        .Select(extension => $"{AssetFolders.Icons}{name}.{extension}")
        .Where(path => ResourceLoader.Exists(path))
        .Select(path => GD.Load<Texture2D>(path))
        .FirstOrDefault();

    private ViewportTexture Photograph(Node3D model, float cameraHeight)
    {
        var viewport = new SubViewport
        {
            Size = new Vector2I(256, 256),
            OwnWorld3D = true,
            TransparentBg = true,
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
        viewport.AddChild(new Camera3D
        {
            Position = new Vector3(0, cameraHeight, 3.2f),
            RotationDegrees = new Vector3(-8, 0, 0),
            Fov = 23,
            Current = true,
        });
        AddChild(viewport);
        return viewport.GetTexture();
    }
}

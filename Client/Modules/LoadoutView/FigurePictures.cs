using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// Pictures for the cards. A figure without an icon in <c>Assets/Icons</c> is drawn once from its 3D model and then reused.
/// </summary>
internal sealed partial class FigurePictures : Node
{
    private const int PictureSize = 512;

    private readonly Dictionary<string, Texture2D?> _pictures = [];

    /// <summary>Head and shoulders. <c>null</c> when there is neither an icon nor a model.</summary>
    public Texture2D? Pawn(PawnTypeId pawn) =>
        Icon(IconNames.Pawn(pawn)) ?? Picture(ModelNames.PawnHead(pawn), () => AssemblePawn(pawn), center: 0.86f, height: 1.4f);

    /// <inheritdoc cref="Pawn"/>
    public Texture2D? Commander(CommanderId commander)
    {
        var model = ModelNames.Commander(commander);
        return Icon(IconNames.Commander(commander)) ?? Picture(model, () => Load(model), center: 1.5f, height: 1.5f);
    }

    /// <summary><c>null</c> until the icon exists.</summary>
    public static Texture2D? Ability(AbilityId ability) => Icon(IconNames.Ability(ability));

    private static Texture2D? Icon(string name)
    {
        var path = $"{AssetFolders.Icons}{name}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private static Node3D? AssemblePawn(PawnTypeId pawn)
    {
        if (Load(ModelNames.PawnBase) is not { } figure) return null;
        if (Load(ModelNames.PawnHead(pawn)) is { } head && figure.FindChild(ModelNames.HeadSocket, owned: false) is { } socket)
        {
            socket.AddChild(head);
            return figure;
        }
        figure.Free();
        return null;
    }

    private static Node3D? Load(string model)
    {
        var path = $"{AssetFolders.Models}{model}.glb";
        return ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path).Instantiate<Node3D>() : null;
    }

    /// <param name="center">Height of the point in the middle of the picture.</param>
    /// <param name="height">How much of the figure fits in the picture.</param>
    private Texture2D? Picture(string name, Func<Node3D?> create, float center, float height)
    {
        if (_pictures.TryGetValue(name, out var known)) return known;
        if (create() is not { } figure) return _pictures[name] = null;

        var studio = new SubViewport
        {
            Size = new Vector2I(PictureSize, PictureSize),
            OwnWorld3D = true,
            TransparentBg = true,
            Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
        };
        figure.RotationDegrees = new Vector3(0, 22, 0);
        studio.AddChild(figure);
        studio.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            Size = height,
            Position = new Vector3(0, center + 0.7f, 4),
            RotationDegrees = new Vector3(-10, 0, 0),
        });
        studio.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-40, -35, 0), LightEnergy = 1.3f });
        studio.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.78f, 0.74f, 1f),
                AmbientLightEnergy = 0.75f,
            },
        });
        AddChild(studio);
        return _pictures[name] = studio.GetTexture();
    }
}

using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// Pictures of pawns and commanders, taken of their 3D models, so a new character needs no graphics here.
/// A picture is returned at once, still empty, and filled in within a few frames. The models are photographed one after
/// another in the same small scene, which keeps the memory use low with a long list.
/// </summary>
internal sealed partial class FigurePictures : Node
{
    /// <summary>The proportions of <see cref="UiNames.PawnDent"/>, so a pawn covers its hollow.</summary>
    public static readonly Vector2I PictureSize = new(600, 760);

    private const float FieldOfView = 18;
    private const float CameraPitch = 0.18f;

    private sealed record Shot(Node3D Figure, float Center, float Height, ImageTexture Picture);

    private readonly Dictionary<string, Texture2D?> _pictures = [];
    private readonly Queue<Shot> _waiting = [];
    private SubViewport _studio = null!;
    private Camera3D _camera = null!;
    private bool _working;

    /// <summary><c>null</c> when the model does not exist.</summary>
    public Texture2D? Pawn(PawnTypeId pawn) => Picture(ModelNames.PawnHead(pawn), () => AssemblePawn(pawn), center: 0.95f, height: 2.3f);

    /// <inheritdoc cref="Pawn"/>
    public Texture2D? Commander(CommanderId commander)
    {
        var model = ModelNames.Commander(commander);
        return Picture(model, () => Load(model), center: 1.07f, height: 2.6f);
    }

    public override void _Ready()
    {
        _studio = new SubViewport
        {
            Size = PictureSize,
            OwnWorld3D = true,
            TransparentBg = true,
            Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        _camera = new Camera3D { Fov = FieldOfView };
        _studio.AddChild(_camera);
        _studio.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-35, -25, 0), LightColor = new Color("fff1dc"), LightEnergy = 1.2f,
        });
        _studio.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("d8ccf0"),
                AmbientLightEnergy = 1.2f,
            },
        });
        AddChild(_studio);
    }

    public override void _ExitTree()
    {
        foreach (var shot in _waiting) shot.Figure.Free();
        _waiting.Clear();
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
    /// <param name="height">How much of the figure's height fits in the picture.</param>
    private Texture2D? Picture(string name, Func<Node3D?> create, float center, float height)
    {
        if (_pictures.TryGetValue(name, out var known)) return known;
        if (create() is not { } figure) return _pictures[name] = null;

        var picture = ImageTexture.CreateFromImage(Image.CreateEmpty(PictureSize.X, PictureSize.Y, true, Image.Format.Rgba8));
        _waiting.Enqueue(new Shot(figure, center, height, picture));
        if (!_working) _ = TakePicturesAsync();
        return _pictures[name] = picture;
    }

    private async Task TakePicturesAsync()
    {
        _working = true;
        while (_waiting.TryDequeue(out var shot))
        {
            var distance = shot.Height / 2 / Mathf.Tan(Mathf.DegToRad(FieldOfView / 2));
            _camera.Position = new Vector3(0, shot.Center + distance * Mathf.Sin(CameraPitch), distance * Mathf.Cos(CameraPitch));
            _camera.Rotation = new Vector3(-CameraPitch, 0, 0);
            _studio.AddChild(shot.Figure);
            _studio.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;

            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;

            // There is no image when nothing is drawn, as in the headless tests.
            if (_studio.GetTexture().GetImage() is { } image && !image.IsEmpty())
            {
                image.Convert(Image.Format.Rgba8);
                image.FixAlphaEdges();
                image.GenerateMipmaps();
                shot.Picture.Update(image);
            }
            _studio.RemoveChild(shot.Figure);
            shot.Figure.QueueFree();
        }
        _working = false;
    }
}

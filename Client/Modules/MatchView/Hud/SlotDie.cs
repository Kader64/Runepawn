using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The viewer's die next to their banner. It stands on its corner and turns slowly until it is touched, then it is thrown up in place
/// and lies there with its value until the move.
/// </summary>
internal sealed partial class SlotDie : Control
{
    /// <summary>Length of an edge on the screen.</summary>
    private const float Edge = 112;
    /// <summary>The picture is higher than the place, because the die flies up.</summary>
    private const int PictureWidth = 328, PictureHeight = 464, BelowDie = 112;
    private const float Fov = 18, NearPlane = 1;
    /// <summary>Of the camera, in edges of the die.</summary>
    private static readonly float Distance = PictureHeight / 2f / Mathf.Tan(Mathf.DegToRad(Fov) / 2) / Edge;
    /// <summary>How much closer to the player the die comes on its way up, for each of its edges.</summary>
    private const float Closer = 0.08f;
    private const float RaysSize = 340, LightSize = 240;
    private const int CaptionHeight = 64, CaptionMiddle = 116, CaptionOutline = 16;
    private const float ShadowDepth = 82, ShadowWidth = 72, ShadowShape = 0.22f, ShadowStrength = 0.55f;

    private readonly Timeline _timeline;
    private readonly Rays _rays = new();
    private readonly TextureRect _light = Look.Picture(Look.Ui(UiNames.Light), default);
    private readonly SubViewport _viewport = new()
    {
        Size = new Vector2I(PictureWidth, PictureHeight),
        OwnWorld3D = true,
        TransparentBg = true,
        Msaa3D = Viewport.Msaa.Msaa4X,
        RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
    };
    private readonly TextureRect _picture = Look.Picture(null, default, TextureRect.StretchModeEnum.Scale);
    private readonly Node3D _die = ModelLibrary.CreateDice();
    private readonly Label _caption = HudStyle.Outlined(HudStyle.Text(TextSize.Text, HorizontalAlignment.Center), CaptionOutline);
    private double _waited;
    private float _height;
    private bool _isRolling;

    public SlotDie(Timeline timeline)
    {
        _timeline = timeline;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    /// <summary>The value that lies there, <c>null</c> while the die waits.</summary>
    public int? Value { get; private set; }
    public string Caption => _caption.Text;

    /// <summary>The value that looks at the player.</summary>
    public int Face => DiceFaces.Front(_die.Quaternion);

    public override void _Ready()
    {
        // The same light as over the board.
        _viewport.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Palette.AmbientLight,
                AmbientLightEnergy = 0.7f,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
            },
        });
        _viewport.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-30, 25, 0), LightColor = Palette.Sun, LightEnergy = 0.85f });
        _viewport.AddChild(_die);

        // The camera looks straight at the resting die, and only the picture reaches further up.
        var unit = NearPlane / Distance / Edge;
        var camera = new Camera3D { Position = new Vector3(0, 0, Distance), Current = true };
        _viewport.AddChild(camera);
        camera.SetFrustum(PictureHeight * unit, new Vector2(0, (PictureHeight / 2f - BelowDie) * unit), NearPlane, Distance * 2);

        AddChild(_viewport);
        _picture.Texture = _viewport.GetTexture();
        _caption.AddThemeColorOverride("font_color", UiColors.Amber);
        foreach (var part in new Control[] { _rays, _light, _picture, _caption }) AddChild(part);
        _rays.ShowBehindParent = _light.ShowBehindParent = true;
        Resized += Arrange;
        Arrange();
        Put(DieMotion.InPlace.Wait(0));
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || Value is not null || _isRolling) return;
        _waited += delta;
        Put(DieMotion.InPlace.Wait(_waited));
    }

    /// <param name="caption">What the player has to do, or nothing while a touch would not work.</param>
    public void ShowWaiting(string caption)
    {
        if (_isRolling) return;
        Value = null;
        Update(caption, SubViewport.UpdateMode.WhenVisible);
    }

    /// <param name="caption">What is added to the value.</param>
    public void ShowValue(int value, string caption)
    {
        if (_isRolling) return;
        Value = value;
        Put((DieMotion.InPlace.Rest(value), 0));
        Update(caption, SubViewport.UpdateMode.Once);
    }

    public async Task RollAsync(int value, CancellationToken cancellation)
    {
        _isRolling = true;
        Value = value;
        Visible = true;
        Update("", SubViewport.UpdateMode.WhenVisible);
        try
        {
            await _timeline.PlayAsync(DieMotion.InPlace.Seconds, t => Put(DieMotion.InPlace.Throw(t * DieMotion.InPlace.Seconds, value, _waited)), cancellation);
        }
        finally
        {
            _isRolling = false;
        }
    }

    public override void _Draw()
    {
        // Smaller and weaker the higher the die is.
        var near = 1 / (1 + _height);
        var middle = Size / 2 + Vector2.Down * ShadowDepth;
        DrawSetTransform(middle, 0, new Vector2(near, ShadowShape * near));
        DrawCircle(Vector2.Zero, ShadowWidth, UiColors.Night with { A = ShadowStrength * near }, antialiased: true);
    }

    private void Update(string caption, SubViewport.UpdateMode mode)
    {
        _caption.Text = caption;
        Look.Fit(_caption, TextSize.Text, Size.X);
        _rays.Visible = _light.Visible = Value is null && caption != "";
        _viewport.RenderTargetUpdateMode = mode;
        QueueRedraw();
    }

    private void Put((Quaternion Turn, float Height) pose)
    {
        _height = Mathf.Max(0, pose.Height);
        _die.Quaternion = pose.Turn.Normalized();
        _die.Position = new Vector3(0, pose.Height, Closer * _height * Distance);
        QueueRedraw();
    }

    private void Arrange()
    {
        var middle = Size / 2;
        _rays.Place(middle, RaysSize);
        (_light.Position, _light.Size) = (middle - Vector2.One * LightSize / 2, Vector2.One * LightSize);
        (_picture.Position, _picture.Size) = (middle + new Vector2(-PictureWidth / 2f, BelowDie - PictureHeight), new Vector2(PictureWidth, PictureHeight));
        (_caption.Position, _caption.Size) = (new Vector2(0, middle.Y - CaptionMiddle - CaptionHeight / 2f), new Vector2(Size.X, CaptionHeight));
    }
}

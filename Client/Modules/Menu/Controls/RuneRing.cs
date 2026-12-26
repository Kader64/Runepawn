using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>A stone ring whose runes light up one after another around the time of the search. Shows that the game is waiting.</summary>
internal sealed partial class RuneRing : Control
{
    private const float SecondsPerRune = 0.45f;

    /// <summary>At the end of the search: how much larger the ring gets, and how large its light is, in the size of the ring.</summary>
    private const float FlashScale = 1.08f, FlashLight = 1.5f;

    /// <summary>Measures of the picture, see <see cref="UiNames.RuneRing"/>.</summary>
    private const float Width = 600, RunesRadius = 216, RuneSize = 25, GlowRadius = 62;
    private static readonly Vector2 PictureSize = new(Width, 616), Middle = new(300, 300);

    private static readonly Color Outline = UiColors.Outline;
    private static readonly Color Dim = new("b79be6");
    private static readonly Color Lit = new("ffd98a");

    private readonly Texture2D _ring = GD.Load<Texture2D>(AssetFolders.Ui + UiNames.RuneRing);
    private readonly GradientTexture2D _glow = new()
    {
        Gradient = new Gradient { Offsets = [0, 1], Colors = [new Color("ffb84d"), new Color("ffb84d00")] },
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1, 0.5f),
        Width = 128,
        Height = 128,
    };
    private Label _time = null!;
    private readonly Motion _motion = new();
    private double _seconds;
    /// <summary>1 when all runes shine.</summary>
    private float _flash;
    /// <summary>The light behind the ring.</summary>
    private float _burst;

    public override void _Ready()
    {
        _time = GetNode<Label>("SearchTime");
        AddChild(_motion);
        Resized += Arrange;
        Arrange();
    }

    /// <summary>All runes light up at once and the ring jumps: the search is over.</summary>
    public void Flash(float seconds) => _motion.Play(seconds, t =>
    {
        // They stay lit until the screen changes.
        _flash = Motion.Slow(Motion.Part(t, 0, 0.4f));
        Motion.Shift(this, Vector2.Zero, 1 + (FlashScale - 1) * Motion.Bump(t));
        _burst = Motion.Bump(Motion.Part(t, 0, 0.9f));
        QueueRedraw();
    });

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _seconds += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0, Vector2.One * (Size.X / Width));
        if (_burst > 0)
        {
            var reach = Vector2.One * Width / 2 * FlashLight;
            DrawTextureRect(_glow, new Rect2(Middle - reach, reach * 2), tile: false, Colors.White with { A = _burst });
        }
        DrawTextureRect(_ring, new Rect2(Vector2.Zero, PictureSize), tile: false);

        var head = _seconds / SecondsPerRune;
        for (var i = 0; i < Runes.Count; i++)
        {
            // How long ago the light passed this rune, as a part of the whole circle.
            var age = Mathf.PosMod(head - i, Runes.Count) / Runes.Count;
            var light = Mathf.Max((float)Math.Pow(1 - age, 1.3), _flash);
            var place = Middle + Vector2.Up.Rotated(Mathf.Tau * i / Runes.Count) * RunesRadius;
            var glow = new Vector2(GlowRadius, GlowRadius);
            DrawTextureRect(_glow, new Rect2(place - glow, glow * 2), tile: false, Colors.White with { A = light });
            Runes.Draw(this, i, place, RuneSize, Outline, 20);
            Runes.Draw(this, i, place, RuneSize, Dim.Lerp(Lit, light), 9);
        }
    }

    private void Arrange()
    {
        var scale = Size.X / Width;
        _time.Size = new Vector2(300, 132);
        _time.Scale = Vector2.One * scale;
        _time.Position = (Middle - _time.Size / 2) * scale;
        QueueRedraw();
    }
}

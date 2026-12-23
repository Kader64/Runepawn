using Godot;

namespace Runepawn.Client.Menu;

/// <summary>The menu's landscape: dusk, hills and standing stones with glowing runes. Drawn once, not every frame.</summary>
internal sealed partial class Backdrop : Control
{
    private static readonly Color SkyTop = new("1b1133");
    private static readonly Color SkyMiddle = new("5a2f74");
    private static readonly Color SkyLow = new("d9694a");
    private static readonly Color Glow = new("ffb36b");
    private static readonly Color[] Hills = [new("6b3568"), new("452655"), new("2b1a42")];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(Motes());
        Resized += PlaceMotes;
        WholeScreen.Cover(this);
        PlaceMotes();
    }

    public override void _Draw()
    {
        var (width, height) = (Size.X, Size.Y);
        var horizon = height * 0.62f;
        Gradient(0, horizon * 0.6f, SkyTop, SkyMiddle);
        Gradient(horizon * 0.6f, horizon * 1.1f, SkyMiddle, SkyLow);

        // The same sky every time.
        var random = new Random(7);
        for (var i = 0; i < 70; i++)
        {
            var y = random.NextSingle();
            DrawCircle(new Vector2(random.NextSingle() * width, y * horizon * 0.7f), 1 + random.NextSingle() * 2.5f,
                new Color(1, 0.95f, 0.85f, (1 - y) * 0.8f));
        }

        var sun = new Vector2(width * 0.5f, horizon * 0.98f);
        for (var i = 60; i > 0; i--) DrawCircle(sun, width * 0.0105f * i, Glow with { A = 0.009f });
        DrawCircle(sun, width * 0.13f, new Color("ffd9a0"), antialiased: true);

        Hill(horizon, 46, 0.4f, 1.3f, Hills[0]);
        Hill(height * 0.68f, 60, 2.2f, 1.0f, Hills[1]);
        Stone(new Vector2(width * 0.12f, height * 0.71f), width * 0.055f, 0.06f, 3);
        Stone(new Vector2(width * 0.28f, height * 0.69f), width * 0.04f, -0.04f, 4);
        Stone(new Vector2(width * 0.74f, height * 0.69f), width * 0.042f, 0.05f, 0);
        Stone(new Vector2(width * 0.9f, height * 0.71f), width * 0.06f, -0.07f, 6);
        Hill(height * 0.77f, 34, 4.1f, 0.8f, Hills[2]);
        Gradient(height * 0.8f, height, Hills[2], SkyTop);
    }

    private void Gradient(float top, float bottom, Color from, Color to) => DrawPolygon(
        [new(0, top), new(Size.X, top), new(Size.X, bottom), new(0, bottom)],
        [from, from, to, to]);

    private void Hill(float top, float bump, float phase, float waves, Color color)
    {
        const int steps = 32;
        var points = new Vector2[steps + 3];
        for (var i = 0; i <= steps; i++)
        {
            var x = (float)i / steps;
            var y = Mathf.Sin(phase + x * Mathf.Tau * waves) + 0.4f * Mathf.Sin(phase * 3 + x * Mathf.Tau * waves * 2.7f);
            points[i] = new Vector2(x * Size.X, top + y * bump);
        }
        points[steps + 1] = Size;
        points[steps + 2] = new Vector2(0, Size.Y);
        DrawColoredPolygon(points, color);
    }

    private void Stone(Vector2 foot, float width, float tilt, int rune)
    {
        DrawSetTransform(foot, tilt);
        var height = width * 3.2f;
        DrawColoredPolygon([new(-width, width), new(-width * 0.9f, -height * 0.8f), new(-width * 0.3f, -height),
            new(width * 0.6f, -height * 0.93f), new(width, -height * 0.6f), new(width * 1.05f, width)], Hills[2]);
        var center = new Vector2(0, -height * 0.52f);
        for (var i = 4; i > 0; i--) DrawCircle(center, width * 0.24f * i, Glow with { A = 0.06f });
        Runes.Draw(this, rune, center, width * 0.42f, Glow, width * 0.13f);
        DrawSetTransform(Vector2.Zero);
    }

    private static CpuParticles2D Motes() => new()
    {
        Name = "Motes",
        Amount = 18,
        Lifetime = 9,
        Preprocess = 9,
        EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
        Direction = Vector2.Up,
        Spread = 25,
        Gravity = Vector2.Zero,
        InitialVelocityMin = 15,
        InitialVelocityMax = 45,
        ScaleAmountMin = 3,
        ScaleAmountMax = 7,
        Color = Glow with { A = 0.5f },
    };

    private void PlaceMotes()
    {
        var motes = GetNode<CpuParticles2D>("Motes");
        motes.Position = new Vector2(Size.X / 2, Size.Y * 0.72f);
        motes.EmissionRectExtents = new Vector2(Size.X / 2, Size.Y * 0.15f);
    }
}

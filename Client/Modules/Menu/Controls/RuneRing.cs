using Godot;

namespace Runepawn.Client.Menu;

/// <summary>A ring of runes that light up one after another. Shows that the game is waiting for something.</summary>
internal sealed partial class RuneRing : Control
{
    private const float SecondsPerRune = 0.45f;

    private static readonly Color Stone = new("3a2659");
    private static readonly Color Edge = new("1d1230");
    private static readonly Color Dim = new("7a62a3");
    private static readonly Color Lit = new("ffb36b");

    private double _time;

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var center = Size / 2;
        var outer = Math.Min(Size.X, Size.Y) / 2;
        DrawCircle(center + new Vector2(0, outer * 0.05f), outer * 0.97f, Edge, antialiased: true);
        DrawCircle(center, outer * 0.95f, Stone, antialiased: true);
        DrawCircle(center, outer * 0.6f, Edge, antialiased: true);

        var head = _time / SecondsPerRune;
        for (var i = 0; i < Runes.Count; i++)
        {
            // How long ago the light passed this rune, as a part of the whole circle.
            var age = Mathf.PosMod(head - i, Runes.Count) / Runes.Count;
            var glow = (float)Math.Pow(1 - age, 2);
            var place = center + Vector2.Up.Rotated(Mathf.Tau * i / Runes.Count) * outer * 0.775f;
            DrawCircle(place, outer * 0.15f, Lit with { A = 0.22f * glow }, antialiased: true);
            Runes.Draw(this, i, place, outer * 0.08f, Dim.Lerp(Lit, glow), outer * 0.028f);
        }
    }
}

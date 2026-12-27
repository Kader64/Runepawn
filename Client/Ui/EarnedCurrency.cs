using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Ui;

/// <summary>
/// Shows what the player has earned: the amounts appear, then coins and crystals fly from them to the balances, and each one that lands
/// adds its part. Lies over the page with the balances and lets touches through.
/// </summary>
internal sealed partial class EarnedCurrency : Control
{
    private const float AppearAt = 0.4f;
    private const float AppearSeconds = 0.25f;
    private const float LeaveAt = 1.0f;
    private const float BetweenPieces = 0.06f;
    private const float FlightSeconds = 0.7f;
    private const float FadeSeconds = 0.25f;
    /// <summary>A screen that has just opened may need long for its first frames, and nothing may be missed then.</summary>
    private const float LongestStep = 0.05f;

    private const int MostPieces = 12;
    private const float SymbolSize = 100;
    private const float PieceSize = 72;
    /// <summary>How far to the sides the pieces spread on their way.</summary>
    private const float Spread = 260;

    private readonly HBoxContainer _amounts = new() { Name = "Amounts", MouseFilter = MouseFilterEnum.Ignore };
    private readonly List<Flight> _flights = [];
    private Control _source = null!;
    private float _height;
    private float _time;

    public bool IsPlaying => _flights.Count > 0;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _amounts.AddThemeConstantOverride("separation", Spacing.Loose);
        _amounts.Visible = false;
        AddChild(_amounts);
        SetProcess(false);
    }

    /// <param name="source">The amounts appear over it, in the middle of its width.</param>
    /// <param name="height">Where on it: 0 is its top and 1 its bottom.</param>
    /// <param name="earned">For each balance how much was earned and how much there is with it. What is not above zero is only shown.</param>
    /// <param name="wait">Seconds before the amounts appear. The balances already show what there was before.</param>
    public void Play(Control source, float height, float wait, params (BalancePlate Plate, int Earned, int Total)[] earned)
    {
        Finish();
        Look.Clear(_amounts);
        (_source, _height, _time) = (source, height, -wait);
        foreach (var (plate, amount, total) in earned)
        {
            plate.Show(total - Math.Max(amount, 0));
            if (amount <= 0) continue;
            var row = AmountRow(plate.Currency, amount);
            _amounts.AddChild(row);
            _flights.Add(new Flight(plate, row.GetChild<Control>(0), amount, total));
        }
        SetProcess(IsPlaying);
    }

    /// <summary>Shows the final balances at once.</summary>
    public void Finish()
    {
        foreach (var flight in _flights) flight.Plate.Show(flight.Total);
        _flights.Clear();
        _amounts.Visible = false;
        SetProcess(false);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _time += Math.Min((float)delta, LongestStep);
        PlaceAmounts();
        foreach (var flight in _flights) Land(flight);
        QueueRedraw();
        if (_flights.All(flight => flight.Landed == flight.Pieces) && _time >= FadeStart + FadeSeconds) Finish();
    }

    public override void _Draw()
    {
        foreach (var flight in _flights)
        {
            var (from, to) = (Point(flight.Symbol, 0.5f), ToLocal(flight.Plate.IconArea));
            for (var i = flight.Landed; i < flight.Pieces; i++)
            {
                var part = (_time - LeaveAt - i * BetweenPieces) / FlightSeconds;
                if (part <= 0) continue;
                // Slowly out of the amount, then faster and faster to the balance.
                var eased = Mathf.Min(part * part, 1);
                var aside = Spread * (i % 2 == 0 ? 1 : -1) * (0.4f + 0.6f * (i % 3) / 2);
                var bend = (from + to.GetCenter()) / 2 + new Vector2(aside, Spread / 2);
                var place = from.Lerp(bend, eased).Lerp(bend.Lerp(to.GetCenter(), eased), eased);
                var size = Vector2.One * Mathf.Lerp(PieceSize, to.Size.X, eased);
                DrawTextureRect(Look.Icon(flight.Plate.Currency), new Rect2(place - size / 2, size), tile: false);
            }
        }
    }

    /// <summary>When the last piece has left the amounts.</summary>
    private float FadeStart => LeaveAt + _flights.Max(flight => flight.Pieces) * BetweenPieces;

    private static HBoxContainer AmountRow(Currency currency, int amount)
    {
        var row = new HBoxContainer { Name = currency.ToString(), MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Label);
        row.AddChild(Look.Symbol(Look.Icon(currency), new Vector2(SymbolSize, SymbolSize)));
        row.AddChild(Look.Plain("+" + Look.Number(amount), ThemeVariations.TitleLabel, default, TextSize.Title));
        return row;
    }

    private void PlaceAmounts()
    {
        var shown = Mathf.Clamp((_time - AppearAt) / AppearSeconds, 0, 1);
        var faded = Mathf.Clamp((_time - FadeStart) / FadeSeconds, 0, 1);
        _amounts.Visible = shown > 0;
        _amounts.Modulate = Colors.White with { A = shown * (1 - faded) };
        _amounts.Size = _amounts.GetCombinedMinimumSize();
        _amounts.PivotOffset = _amounts.Size / 2;
        _amounts.Scale = Vector2.One * Mathf.Lerp(0.6f, 1, Mathf.Sin(shown * Mathf.Pi / 2));
        _amounts.Position = Point(_source, _height) - _amounts.Size / 2;
    }

    private void Land(Flight flight)
    {
        var landed = Math.Clamp(Mathf.FloorToInt((_time - LeaveAt - FlightSeconds) / BetweenPieces) + 1, 0, flight.Pieces);
        if (landed == flight.Landed) return;
        flight.Landed = landed;
        flight.Plate.Receive(flight.Total - flight.Earned + (int)((long)flight.Earned * landed / flight.Pieces));
    }

    /// <summary>In the middle of the width of a control.</summary>
    private Vector2 Point(Control control, float height) =>
        GetGlobalTransform().AffineInverse() * (control.GetGlobalTransform() * (control.Size * new Vector2(0.5f, height)));

    private Rect2 ToLocal(Rect2 globalArea) => GetGlobalTransform().AffineInverse() * globalArea;

    /// <param name="symbol">Where the pieces leave from.</param>
    private sealed class Flight(BalancePlate plate, Control symbol, int earned, int total)
    {
        public BalancePlate Plate { get; } = plate;
        public Control Symbol { get; } = symbol;
        public int Earned { get; } = earned;
        public int Total { get; } = total;
        /// <summary>A small amount has a piece for each unit.</summary>
        public int Pieces { get; } = Math.Min(earned, MostPieces);
        public int Landed { get; set; }
    }
}

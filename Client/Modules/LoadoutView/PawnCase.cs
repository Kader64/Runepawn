using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The case with the loadout: four places for pawns and a strip with the commander below them. The strip also carries the status:
/// a short one stands in place of the caption, and a question or a failure takes the whole strip until it is answered.
/// It only shows what it is given and reports touches.
/// </summary>
internal sealed partial class PawnCase : Control
{
    /// <summary>The first card, and the distance to the next one: a card is 224 wide with a gap of 24.</summary>
    private static readonly Vector2 FirstPlace = new(32, 32);
    private const int PlaceStep = Place.Width + 24;
    private const int StatusSize = 46;

    private readonly List<Place> _places = [];
    private Label _status = null!;

    public event Action? CommanderPressed;
    public event Action<int>? PlacePressed;
    public event Action? StatusPressed;

    public override void _Ready()
    {
        _status = GetNode<Label>("%Status");
        GetNode<Button>("%Lid").Pressed += () => CommanderPressed?.Invoke();
        GetNode<Button>("%StatusButton").Pressed += () => StatusPressed?.Invoke();

        for (var i = 0; i < LoadoutEditor.SlotCount; i++)
        {
            var slot = i;
            var place = new Place { Name = $"Place{slot}", Position = FirstPlace + new Vector2(slot * PlaceStep, 0) };
            place.Pressed += () => PlacePressed?.Invoke(slot);
            _places.Add(place);
            GetNode("%Places").AddChild(place);
        }
    }

    public void ShowCommander(CommanderDefinition? commander, Texture2D? picture)
    {
        GetNode<Button>("%Lid").Disabled = commander is null;
        GetNode<TextureRect>("%Commander").Texture = picture;
        GetNode<Label>("%CommanderName").Text = commander?.NameKey ?? "loadout.commander.none";
        Look.Fit(GetNode<Label>("%CommanderName"), 60, 420);
    }

    /// <param name="pawn"><c>null</c> leaves the place empty.</param>
    public void ShowPawn(int slot, PawnDefinition? pawn, string? set, bool highlighted) =>
        _places[slot].Show(pawn, set, highlighted);

    /// <summary>Nothing to report: the strip shows only the commander.</summary>
    public void HideStatus() => ShowStatus("", ThemeVariations.SuccessLabel, takesStrip: false);

    /// <param name="variation">A label from <see cref="ThemeVariations"/>.</param>
    /// <param name="takesStrip">Covers the commander and can be touched, which is reported by <see cref="StatusPressed"/>.</param>
    /// <param name="canCancel">Shows a cross.</param>
    public void ShowStatus(string text, string variation, bool takesStrip, bool canCancel = false)
    {
        _status.Text = text;
        _status.ThemeTypeVariation = variation;
        _status.HorizontalAlignment = takesStrip ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        Look.Fit(_status, StatusSize, takesStrip ? 760 : 420);
        GetNode<Button>("%StatusButton").Visible = takesStrip;
        GetNode<Control>("%Cancel").Visible = canCancel;
        foreach (var name in new[] { "%Niche", "%CommanderClip", "%CommanderName", "%Lid" }) GetNode<Control>(name).Visible = !takesStrip;
        GetNode<Control>("%CommanderCaption").Visible = text == "";
    }

    /// <summary>A recess in the shape of a card, which stays around the card that lies in it.</summary>
    private sealed partial class Place : Button
    {
        public const int Width = 224;
        private const int Height = 300;
        /// <summary>How far the recess reaches out from under the card.</summary>
        private const int Rim = 8;
        private const int NameSize = 36;

        private readonly Panel _frame = new() { ThemeTypeVariation = ThemeVariations.CaseSlotChosenPanel, MouseFilter = MouseFilterEnum.Ignore };
        private readonly TextureRect _dent = Look.Picture(Look.Ui(UiNames.PawnDent), new Rect2(27, -24, 170, 216));
        private readonly Label _empty = Look.Line("loadout.slot.empty", ThemeVariations.NoteLabel, NameSize, new Rect2(0, 222, Width, 56));
        private CharacterCard? _card;

        public Place()
        {
            Size = new Vector2(Width, Height);
            MouseFilter = MouseFilterEnum.Pass;
            foreach (var style in new[] { "normal", "hover", "pressed", "hover_pressed" }) AddThemeStyleboxOverride(style, new StyleBoxEmpty());
        }

        public override void _Ready()
        {
            var recess = new Rect2(Vector2.Zero, Size).Grow(Rim);
            (_frame.Position, _frame.Size) = (recess.Position, recess.Size);
            AddChild(Look.Picture(Look.Ui(UiNames.CardSlot), recess));
            AddChild(_dent);
            AddChild(_empty);
            AddChild(_frame);
        }

        public void Show(PawnDefinition? pawn, string? set, bool highlighted)
        {
            _frame.Visible = highlighted;
            _dent.Visible = _empty.Visible = pawn is null;
            if (_card is not null)
            {
                RemoveChild(_card);
                _card.QueueFree();
            }
            _card = pawn is null ? null : new CharacterCard(pawn.Id.Value, set, pawn.NameKey, NameSize, Width);
            if (_card is null) return;
            AddChild(_card);
            MoveChild(_card, 1);
        }
    }
}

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
    private const int FirstPlace = 64;
    private const int PlaceStep = 232;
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
            var place = new Place { Name = $"Place{slot}", Position = new Vector2(FirstPlace + slot * PlaceStep, 60) };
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

    /// <summary>The card of a pawn, or a hollow when the place is empty.</summary>
    private sealed partial class Place : Button
    {
        public const int Width = 208;
        private const int Height = 280;

        private readonly Panel _frame = new() { ThemeTypeVariation = ThemeVariations.CaseSlotChosenPanel, MouseFilter = MouseFilterEnum.Ignore };
        private readonly TextureRect _dent = Look.Picture(Look.Ui(UiNames.PawnDent), new Rect2(0, 0, Width, 224));
        private readonly Label _empty = Look.Line("loadout.slot.empty", ThemeVariations.NoteLabel, 40, new Rect2(0, 216, Width, 56));
        private CharacterCard? _card;

        public Place()
        {
            Size = new Vector2(Width, Height);
            MouseFilter = MouseFilterEnum.Pass;
            foreach (var style in new[] { "normal", "hover", "pressed", "hover_pressed" }) AddThemeStyleboxOverride(style, new StyleBoxEmpty());
        }

        public override void _Ready()
        {
            _frame.Position = Vector2.One * -8;
            _frame.Size = Size + Vector2.One * 16;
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
            _card = pawn is null ? null : new CharacterCard(pawn.Id.Value, set, pawn.NameKey, 40, Width);
            if (_card is null) return;
            AddChild(_card);
            MoveChild(_card, 0);
        }
    }
}

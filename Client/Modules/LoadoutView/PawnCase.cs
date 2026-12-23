using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The open case with the loadout: the commander in the lid, four places for pawns in the tray and one line of status.
/// It only shows what it is given and reports touches.
/// </summary>
internal sealed partial class PawnCase : Control
{
    private const int FirstPlace = 58;
    private const int PlaceStep = 233;
    private const int StatusSize = 48;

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
            var place = new Place { Name = $"Place{slot}", Position = new Vector2(FirstPlace + slot * PlaceStep, 292) };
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
        Look.Fit(GetNode<Label>("%CommanderName"), 64, 420);

        // The first line of a description says what the commander does, see Shared/Balance/README.md.
        var effect = GetNode<Label>("%CommanderEffect");
        effect.Text = commander is null ? "" : Tr(commander.DescriptionKey).Split('\n')[0].Replace("**", "");
        Look.Fit(effect, 42, 736);
    }

    /// <param name="pawn"><c>null</c> leaves the place empty.</param>
    public void ShowPawn(int slot, PawnDefinition? pawn, Texture2D? picture, bool highlighted) =>
        _places[slot].Show(pawn, picture, highlighted);

    /// <param name="variation">A label from <see cref="ThemeVariations"/>.</param>
    /// <param name="canCancel">Shows a cross. A touch is reported by <see cref="StatusPressed"/>.</param>
    public void ShowStatus(string text, string variation, bool canPress, bool canCancel = false)
    {
        _status.Text = text;
        _status.ThemeTypeVariation = variation;
        Look.Fit(_status, StatusSize, _status.Size.X);
        GetNode<Button>("%StatusButton").Visible = canPress;
        GetNode<Control>("%Cancel").Visible = canCancel;
    }

    /// <summary>A hollow with the pawn that covers it and a name plate.</summary>
    private sealed partial class Place : Button
    {
        private const int Width = 226;
        private static readonly Rect2 Figure = new(-32, -78, 290, 367);

        private readonly Panel _frame = new() { ThemeTypeVariation = ThemeVariations.CaseSlotChosenPanel, MouseFilter = MouseFilterEnum.Ignore };
        private readonly TextureRect _pawn = Look.Picture(null, Figure);
        private readonly Panel _plate = new() { Position = new Vector2(6, 294), Size = new Vector2(Width - 12, 72), MouseFilter = MouseFilterEnum.Ignore };
        private readonly Label _name = Look.Line("", ThemeVariations.NamePlateLabel, 40, new Rect2(6, 294, Width - 12, 66));

        public Place()
        {
            Size = new Vector2(Width, 366);
            MouseFilter = MouseFilterEnum.Pass;
            foreach (var style in new[] { "normal", "hover", "pressed", "hover_pressed" }) AddThemeStyleboxOverride(style, new StyleBoxEmpty());
        }

        public override void _Ready()
        {
            _frame.Size = Size;
            AddChild(_frame);
            AddChild(Look.Picture(Look.Ui(UiNames.PawnDent), Figure));
            AddChild(_pawn);
            AddChild(_plate);
            AddChild(_name);
        }

        public void Show(PawnDefinition? pawn, Texture2D? picture, bool highlighted)
        {
            _frame.Visible = highlighted;
            _pawn.Texture = picture;
            _plate.ThemeTypeVariation = pawn is null ? ThemeVariations.NamePlateEmptyPanel : ThemeVariations.NamePlatePanel;
            _name.ThemeTypeVariation = pawn is null ? ThemeVariations.NoteLabel : ThemeVariations.NamePlateLabel;
            _name.Text = pawn?.NameKey ?? "loadout.slot.empty";
            Look.Fit(_name, 40, Width - 36);
        }
    }
}

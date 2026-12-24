using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The case with the open loadout in two parts from edge to edge. The first has the tabs of all loadouts that grow out of it, four places for pawns
/// and a bar with the status. The second has the card of the commander and what it does.
/// It only shows what it is given and reports touches.
/// </summary>
internal sealed partial class PawnCase : Control
{
    /// <summary>Four cards fill the content of a screen.</summary>
    private const int PlaceStep = Place.Width + Spacing.Label;

    private readonly List<Place> _places = [];
    private readonly RuleText _description = new() { Name = "Text" };
    private Label _status = null!;

    public event Action? CommanderPressed;
    public event Action<int>? PlacePressed;
    public event Action? StatusPressed;
    /// <summary>With the number of the loadout, from 1.</summary>
    public event Action<int>? TabPressed;

    public override void _Ready()
    {
        _status = GetNode<Label>("%Status");
        var rules = GetNode<Control>("%Description");
        _description.Size = rules.Size;
        rules.AddChild(_description);
        ButtonSound.Silence(GetNode<Button>("%Lid"));
        GetNode<Button>("%Lid").Pressed += () => CommanderPressed?.Invoke();
        GetNode<Button>("%StatusButton").Pressed += () => StatusPressed?.Invoke();

        for (var i = 0; i < LoadoutEditor.SlotCount; i++)
        {
            var slot = i;
            var place = new Place { Name = $"Place{slot}", Position = new Vector2(slot * PlaceStep, 0) };
            place.Pressed += () => PlacePressed?.Invoke(slot);
            _places.Add(place);
            GetNode("%Places").AddChild(place);
        }
    }

    /// <summary>The bands reach both edges of the screen, however wide it is.</summary>
    public void FitBands(float screenWidth)
    {
        var bands = GetNode<Control>("%Bands");
        (bands.OffsetLeft, bands.OffsetRight) = ((CustomMinimumSize.X - screenWidth) / 2, (CustomMinimumSize.X + screenWidth) / 2);
    }

    /// <param name="names">Translated.</param>
    /// <param name="open">Number of the open loadout, from 1.</param>
    public void ShowTabs(IReadOnlyList<string> names, int open)
    {
        var row = GetNode<Container>("%Tabs");
        if (row.GetChildCount() != names.Count) AddTabs(row, names.Count);
        for (var i = 0; i < names.Count; i++)
        {
            var tab = row.GetChild<Button>(i);
            tab.Text = names[i];
            tab.SetPressedNoSignal(i + 1 == open);
        }
    }

    private void AddTabs(Container row, int count)
    {
        Look.Clear(row);
        var group = new ButtonGroup();
        for (var i = 1; i <= count; i++)
        {
            var number = i;
            var tab = new TouchButton
            {
                ThemeTypeVariation = ThemeVariations.CaseTabButton,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = group,
                MouseFilter = MouseFilterEnum.Pass,
            };
            tab.Pressed += () => TabPressed?.Invoke(number);
            row.AddChild(tab);
        }
    }

    /// <param name="commander"><c>null</c> leaves the place empty.</param>
    public void ShowCommander(CommanderDefinition? commander, ILocalizer texts)
    {
        GetNode<Button>("%Lid").Disabled = commander is null;
        var (place, limits) = (GetNode("%Commander"), GetNode("%Limits"));
        Look.Clear(place);
        Look.Clear(limits);
        _description.Visible = commander is not null;
        if (commander is null)
        {
            place.AddChild(Place.Recess());
            return;
        }
        place.AddChild(CharacterCard.ForCommander(commander, Place.Width));
        limits.AddChild(AbilityTags.Of(commander, texts));
        _description.Show(texts.Translate(commander.DescriptionKey), detailed: false);
    }

    /// <param name="pawn"><c>null</c> leaves the place empty.</param>
    public void ShowPawn(int slot, PawnDefinition? pawn, PawnSetId? set, bool highlighted) =>
        _places[slot].Show(pawn, set, highlighted);

    /// <param name="variation">A label from <see cref="ThemeVariations"/>.</param>
    /// <param name="canPress">A touch is reported by <see cref="StatusPressed"/>.</param>
    /// <param name="canCancel">Shows a cross.</param>
    public void ShowStatus(string text, string variation, bool canPress = false, bool canCancel = false)
    {
        _status.Text = text;
        _status.ThemeTypeVariation = variation;
        Look.Fit(_status, TextSize.Text);
        GetNode<Button>("%StatusButton").Visible = canPress;
        GetNode<Control>("%Cancel").Visible = canCancel;
    }

    /// <summary>A card, or an empty recess in its shape.</summary>
    private sealed partial class Place : CardButton
    {
        public const int Width = 246;
        /// <summary>How far the recess reaches out from under the card.</summary>
        private const int Rim = 8;

        private readonly Panel _frame = new() { ThemeTypeVariation = ThemeVariations.CaseSlotChosenPanel, MouseFilter = MouseFilterEnum.Ignore };
        private TextureRect _recess = null!;
        private CharacterCard? _card;

        public Place()
        {
            Size = new Vector2(Width, CharacterCard.HeightFor(Width));
            ButtonSound.Silence(this);
        }

        public static TextureRect Recess() =>
            Look.Picture(Look.Ui(UiNames.CardSlot), new Rect2(0, 0, Width, CharacterCard.HeightFor(Width)).Grow(Rim));

        public override void _Ready()
        {
            _recess = Recess();
            (_frame.Position, _frame.Size) = (_recess.Position, _recess.Size);
            AddChild(_recess);
            AddChild(_frame);
        }

        public void Show(PawnDefinition? pawn, PawnSetId? set, bool highlighted)
        {
            _frame.Visible = highlighted;
            if (_card is not null)
            {
                RemoveChild(_card);
                _card.QueueFree();
            }
            _recess.Visible = pawn is null;
            _card = pawn is null ? null : CharacterCard.ForPawn(pawn, set, Width);
            if (_card is null) return;
            AddChild(_card);
            MoveChild(_card, 1);
        }
    }
}

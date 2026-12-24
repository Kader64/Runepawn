using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The case with the open loadout, a band from edge to edge: tabs of all loadouts that grow out of it, four places for pawns and a strip
/// with the commander below them. The strip also carries the status:
/// a short one stands in place of the caption, and a question or a failure takes the whole strip until it is answered.
/// It only shows what it is given and reports touches.
/// </summary>
internal sealed partial class PawnCase : Control
{
    /// <summary>Four cards fill the content of a screen.</summary>
    private const int PlaceStep = Place.Width + Spacing.Label;

    private readonly List<Place> _places = [];
    private Label _status = null!;

    public event Action? CommanderPressed;
    public event Action<int>? PlacePressed;
    public event Action? StatusPressed;
    /// <summary>With the number of the loadout, from 1.</summary>
    public event Action<int>? TabPressed;

    public override void _Ready()
    {
        _status = GetNode<Label>("%Status");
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

    /// <summary>The band reaches both edges of the screen, however wide it is.</summary>
    public void FitBand(float screenWidth)
    {
        var band = GetNode<Control>("%Band");
        (band.OffsetLeft, band.OffsetRight) = ((CustomMinimumSize.X - screenWidth) / 2, (CustomMinimumSize.X + screenWidth) / 2);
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

    public void ShowCommander(CommanderDefinition? commander, Texture2D? picture)
    {
        GetNode<Button>("%Lid").Disabled = commander is null;
        GetNode<TextureRect>("%Commander").Texture = picture;
        GetNode<Label>("%CommanderName").Text = commander?.NameKey ?? "loadout.commander.none";
        Look.Fit(GetNode<Label>("%CommanderName"), TextSize.Strong, 420);
    }

    /// <param name="pawn"><c>null</c> leaves the place empty.</param>
    public void ShowPawn(int slot, PawnDefinition? pawn, PawnSetId? set, bool highlighted) =>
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
        Look.Fit(_status, TextSize.Text, takesStrip ? 760 : 420);
        GetNode<Button>("%StatusButton").Visible = takesStrip;
        GetNode<Control>("%Cancel").Visible = canCancel;
        foreach (var name in new[] { "%Niche", "%CommanderClip", "%CommanderName", "%Lid" }) GetNode<Control>(name).Visible = !takesStrip;
        GetNode<Control>("%CommanderCaption").Visible = text == "";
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

        public override void _Ready()
        {
            var recess = new Rect2(Vector2.Zero, Size).Grow(Rim);
            (_frame.Position, _frame.Size) = (recess.Position, recess.Size);
            _recess = Look.Picture(Look.Ui(UiNames.CardSlot), recess);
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

using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The case with the open loadout, a band from edge to edge: tabs of all loadouts that grow out of it, four places for pawns, and a bar with the
/// commander below them. The status stands on the bar: a short one under the name, and a question or a failure in place of the name until it is
/// answered. The picture of the commander always stays.
/// It only shows what it is given and reports touches.
/// </summary>
internal sealed partial class PawnCase : Control
{
    /// <summary>Four cards fill the content of a screen.</summary>
    private const int PlaceStep = Place.Width + Spacing.Label;

    /// <summary>Under the name, and in the middle of the bar with room for a cross on the right.</summary>
    private static readonly Rect2 ShortStatus = new(278, 626, 722, 64), LongStatus = new(278, 554, 650, 120);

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

    /// <param name="commander"><c>null</c> leaves the frame empty. A touch is still reported, so that the player can be shown where to choose one.</param>
    public void ShowCommander(CommanderDefinition? commander)
    {
        GetNode<Label>("%CommanderName").Text = commander?.NameKey ?? "loadout.no_commander";
        var place = GetNode("%Commander");
        Look.Clear(place);
        place.AddChild(new CommanderPortrait(commander));
    }

    /// <param name="pawn"><c>null</c> leaves the place empty.</param>
    public void ShowPawn(int slot, PawnDefinition? pawn, PawnSetId? set, bool highlighted) =>
        _places[slot].Show(pawn, set, highlighted);

    /// <summary>The player has just put a pawn in this place.</summary>
    /// <param name="wait">Seconds until the case can be seen.</param>
    public void JumpIn(int slot, float wait = 0) => _places[slot].JumpIn(wait);

    /// <summary>Nothing to report: the bar only says who stands on it.</summary>
    public void HideStatus() => ShowStatus("loadout.commander", ThemeVariations.AccentLabel, takesBar: false);

    /// <param name="variation">A label from <see cref="ThemeVariations"/>.</param>
    /// <param name="takesBar">Covers the name of the commander and can be touched, which is reported by <see cref="StatusPressed"/>.</param>
    /// <param name="canCancel">Shows a cross.</param>
    public void ShowStatus(string text, string variation, bool takesBar, bool canCancel = false)
    {
        _status.Text = text;
        _status.ThemeTypeVariation = variation;
        _status.HorizontalAlignment = takesBar ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        var place = takesBar ? LongStatus : ShortStatus;
        (_status.Position, _status.Size) = (place.Position, place.Size);
        Look.Fit(_status, TextSize.Text);
        GetNode<Button>("%StatusButton").Visible = takesBar;
        GetNode<Control>("%Cancel").Visible = canCancel;
        GetNode<Control>("%CommanderName").Visible = GetNode<Control>("%Lid").Visible = !takesBar;
    }

    /// <summary>A card, or an empty recess in its shape.</summary>
    private sealed partial class Place : CardButton
    {
        public const int Width = 246;
        /// <summary>How far the gold frame of a place to choose reaches out from the card.</summary>
        private const int Rim = 8;
        private const float SmallCard = 0.6f, Overshoot = 1.9f;

        private readonly Panel _frame = new() { ThemeTypeVariation = ThemeVariations.CaseSlotChosenPanel, MouseFilter = MouseFilterEnum.Ignore };
        private TextureRect _recess = null!;
        private readonly Motion _motion = new();
        private CharacterCard? _card;
        private (PawnTypeId, PawnSetId?)? _shown;

        public Place()
        {
            Size = new Vector2(Width, CharacterCard.HeightFor(Width));
            ButtonSound.Silence(this);
        }

        public override void _Ready()
        {
            var place = new Rect2(Vector2.Zero, Size);
            var frame = place.Grow(Rim);
            (_frame.Position, _frame.Size) = (frame.Position, frame.Size);
            _recess = Look.Picture(Look.Ui(UiNames.CardSlot), place);
            AddChild(_recess);
            AddChild(_frame);
            AddChild(_motion);
        }

        public void JumpIn(float wait) => _motion.Play(wait + Motion.PlaceSeconds, t =>
        {
            // The pawn may already be gone again.
            if (_card is null) return;
            var came = Motion.Part(t, wait / (wait + Motion.PlaceSeconds), 1);
            Motion.Fade(_card, Mathf.Min(came * 3, 1));
            Motion.Shift(_card, Vector2.Zero, Mathf.Lerp(SmallCard, 1, Motion.Settle(came, Overshoot)));
        });

        public void Show(PawnDefinition? pawn, PawnSetId? set, bool highlighted)
        {
            _frame.Visible = highlighted;
            // The list is drawn again after every save, and a card that is still jumping must stay.
            (PawnTypeId, PawnSetId?)? shown = pawn is null ? null : (pawn.Id, set);
            if (_recess.Visible == pawn is null && _shown == shown) return;
            _shown = shown;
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

using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The loadout on top, the collection below. Works as a whole screen and as a tab of the main menu.
/// </summary>
internal sealed partial class LoadoutScreen : Control, IScreen
{
    private const int MinCardWidth = 300;

    private static readonly (string Key, AbilityKind? Kind)[] Filters =
    [
        ("loadout.filter.all", null),
        ("loadout.kind.passive", AbilityKind.Passive),
        ("loadout.kind.active", AbilityKind.Active),
        ("loadout.kind.active_turn", AbilityKind.ActiveTurn),
    ];

    private readonly CancellationTokenSource _closed = new();
    private LoadoutEditor _editor = null!;
    private ILocalizer _texts = null!;
    private IScreenNavigator _navigator = null!;
    private DetailsSheet _details = null!;
    private GridContainer _pawnGrid = null!;

    private readonly FigurePictures _pictures = new();
    private readonly AudioStreamPlayer _click = new() { Name = "Click", Bus = AudioBuses.Effects };
    private AbilityKind? _filter;
    /// <summary>Pawn waiting for the player to point at the slot it should take.</summary>
    private PawnTypeId? _incoming;

    public void Initialize(IServiceProvider services)
    {
        _editor = new LoadoutEditor(services.GetRequiredService<ILoadoutClient>());
        _texts = services.GetRequiredService<ILocalizer>();
        _navigator = services.GetRequiredService<IScreenNavigator>();
    }

    public override void _Ready()
    {
        _details = GetNode<DetailsSheet>("Details");
        _pawnGrid = GetNode<GridContainer>("%PawnGrid");

        AddChild(_pictures);
        _click.Stream = GD.Load<AudioStream>($"{AssetFolders.Sounds}{SoundNames.ButtonPress}.wav");
        AddChild(_click);

        // As a tab, the menu's own bar is the way out.
        var back = GetNode<Button>("%Back");
        back.Visible = _navigator.Current == ScreenId.Loadout;
        back.Pressed += () => _navigator.Show(ScreenId.Home);

        GetNode<Button>("%RetryLoad").Pressed += Load;
        GetNode<Button>("%RetrySave").Pressed += _editor.RetrySave;
        GetNode<Button>("%CancelSwap").Pressed += () => SetIncoming(null);
        AddFilters();
        foreach (var button in FindChildren("*", nameof(BaseButton), owned: false)) AddClick((BaseButton)button);
        Resized += FitColumns;
        FitColumns();

        _editor.Changed += Render;
        Load();
    }

    public override void _ExitTree()
    {
        // A save that is still running finishes without the screen.
        _editor.Changed -= Render;
        _closed.Cancel();
    }

    public override void _Notification(int what)
    {
        // Nodes translate plain keys themselves. The texts with numbers are made in Render.
        if (what == NotificationTranslationChanged && IsNodeReady()) Render();
    }

    private void Load() => _ = _editor.LoadAsync(_closed.Token);

    private void Render()
    {
        GetNode<Control>("%Content").Visible = _editor.IsLoaded;
        GetNode<Control>("%Message").Visible = !_editor.IsLoaded;
        GetNode<Label>("%MessageText").Text = _editor.LoadError is { } error ? ErrorKey(error) : "loadout.loading";
        GetNode<Button>("%RetryLoad").Visible = _editor.LoadError is not null;
        if (!_editor.IsLoaded) return;

        RenderLoadout();
        RenderStatus();
        RenderCollection();
    }

    private void RenderLoadout()
    {
        var commanderSlot = GetNode<Container>("%CommanderSlot");
        Look.Clear(commanderSlot);
        var commander = _editor.Commanders.FirstOrDefault(c => c.Id == _editor.Commander);
        var commanderCard = SlabButton.ForCommander(commander, PictureOf(commander), "loadout.commander", owned: true, chosen: false);
        commanderCard.Disabled = commander is null;
        if (commander is not null) commanderCard.Pressed += () => ShowCommander(commander);
        AddClick(commanderCard);
        commanderSlot.AddChild(commanderCard);

        var slots = GetNode<Container>("%Slots");
        Look.Clear(slots);
        for (var i = 0; i < LoadoutEditor.SlotCount; i++)
        {
            var slot = i;
            var pawn = _editor.Pawn(_editor.Slots[slot]);
            var card = SlabButton.ForSlot(pawn, PictureOf(pawn), highlighted: _incoming is not null);
            card.Pressed += () => OnSlotPressed(slot, pawn);
            AddClick(card);
            slots.AddChild(card);
        }
    }

    private void RenderStatus()
    {
        var status = GetNode<Label>("%Status");
        (status.Text, status.ThemeTypeVariation) = _incoming is { } incoming
            ? (_texts.Translate("loadout.status.swap", _texts.Translate(_editor.Pawn(incoming)!.NameKey)), "")
            : _editor.SaveState switch
            {
                SaveState.Saved => ("loadout.status.saved", "SuccessLabel"),
                SaveState.Saving => ("loadout.status.saving", ""),
                SaveState.Failed => (ErrorKey(_editor.SaveError!), "ErrorLabel"),
                _ => _editor.MissingPawns > 0
                    ? (_texts.Translate("loadout.status.missing_pawns", _editor.MissingPawns), "ErrorLabel")
                    : ("loadout.status.missing_commander", "ErrorLabel"),
            };
        GetNode<Button>("%CancelSwap").Visible = _incoming is not null;
        GetNode<Button>("%RetrySave").Visible = _incoming is null && _editor.SaveState == SaveState.Failed;
    }

    private void RenderCollection()
    {
        Look.Clear(_pawnGrid);
        foreach (var pawn in _editor.PawnsOf(_filter))
        {
            var card = SlabButton.ForPawn(pawn, PictureOf(pawn), _editor.Owns(pawn.Id), _editor.SlotOf(pawn.Id) >= 0);
            card.Pressed += () => ShowPawn(pawn);
            AddClick(card);
            _pawnGrid.AddChild(card);
        }

        var commanders = GetNode<Container>("%CommanderGrid");
        Look.Clear(commanders);
        foreach (var commander in _editor.Commanders)
        {
            var (owned, chosen) = (_editor.Owns(commander.Id), _editor.Commander == commander.Id);
            var caption = !owned ? "loadout.card.locked" : chosen ? "loadout.card.chosen" : "loadout.card.available";
            var card = SlabButton.ForCommander(commander, PictureOf(commander), caption, owned, chosen);
            card.Pressed += () => ShowCommander(commander);
            AddClick(card);
            commanders.AddChild(card);
        }
    }

    private Texture2D? PictureOf(PawnDefinition? pawn) => pawn is null ? null : _pictures.Pawn(pawn.Id);

    private Texture2D? PictureOf(CommanderDefinition? commander) =>
        commander is null ? null : _pictures.Commander(commander.Id);

    private void OnSlotPressed(int slot, PawnDefinition? pawn)
    {
        if (_incoming is { } incoming)
        {
            _incoming = null;
            _editor.Place(incoming, slot);
        }
        else if (pawn is not null)
        {
            ShowPawn(pawn);
        }
        else
        {
            GetNode<ScrollContainer>("%Collection").EnsureControlVisible(_pawnGrid);
        }
    }

    private void ShowPawn(PawnDefinition pawn)
    {
        SetIncoming(null);
        if (!_editor.Owns(pawn.Id))
            _details.Open(pawn, PictureOf(pawn), _texts, null, null);
        else if (_editor.SlotOf(pawn.Id) >= 0)
            _details.Open(pawn, PictureOf(pawn), _texts, "loadout.action.remove", () => _editor.Remove(pawn.Id));
        else if (_editor.MissingPawns > 0)
            _details.Open(pawn, PictureOf(pawn), _texts, "loadout.action.add", () => _editor.Add(pawn.Id));
        else
            _details.Open(pawn, PictureOf(pawn), _texts, "loadout.action.swap", () => SetIncoming(pawn.Id));
    }

    private void ShowCommander(CommanderDefinition commander)
    {
        SetIncoming(null);
        var canChoose = _editor.Owns(commander.Id) && _editor.Commander != commander.Id;
        _details.Open(commander, PictureOf(commander), _texts, canChoose ? "loadout.action.choose" : null, () => _editor.Choose(commander.Id));
    }

    private void SetIncoming(PawnTypeId? pawn)
    {
        if (_incoming == pawn) return;
        _incoming = pawn;
        RenderLoadout();
        RenderStatus();
    }

    /// <summary>The menu does not add its own click to the buttons of a mounted tab.</summary>
    private void AddClick(BaseButton button) => button.ButtonDown += () => _click.Play();

    private void AddFilters()
    {
        var row = GetNode<Container>("%Filters");
        var group = new ButtonGroup();
        foreach (var (key, kind) in Filters)
        {
            var button = new Button
            {
                Text = key,
                ToggleMode = true,
                ButtonGroup = group,
                ButtonPressed = kind == _filter,
                MouseFilter = MouseFilterEnum.Pass,
            };
            row.AddChild(button);
            var chosen = (StyleBoxFlat)button.GetThemeStylebox("pressed", "Button").Duplicate();
            chosen.BgColor = Look.Cream;
            foreach (var state in new[] { "pressed", "hover_pressed" })
            {
                button.AddThemeStyleboxOverride(state, chosen);
                button.AddThemeColorOverride($"font_{state}_color", Look.Hollow);
            }
            button.Pressed += () =>
            {
                _filter = kind;
                RenderCollection();
            };
        }
    }

    /// <summary>Three cards in a row on a phone, more on a wide tablet.</summary>
    private void FitColumns() => _pawnGrid.Columns = Math.Max(3, (int)(Size.X / (MinCardWidth + 60)));

    private static string ErrorKey(Contracts.Common.Error error) => "error." + error.Code;
}

using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The case with the loadout and the collection below, which scroll together.
/// Works as a whole screen and as a tab of the main menu.
/// </summary>
internal sealed partial class LoadoutScreen : Control, IScreen, IBackButtonHandler
{
    private const int Columns = 3;
    /// <summary>For unfolded phones and tablets.</summary>
    private const int MostColumns = 4;

    private const float ScrollSeconds = 0.3f;
    private const int FilterFont = 38;
    private const int SmallestFilterFont = 28;

    private readonly CancellationTokenSource _closed = new();
    private readonly FigurePictures _pictures = new();
    private readonly AudioStreamPlayer _click = new() { Name = "Click", Bus = AudioBuses.Effects };
    private LoadoutEditor _editor = null!;
    private ILocalizer _texts = null!;
    private IScreenNavigator _navigator = null!;
    private DetailsSheet _details = null!;
    private PawnCase _case = null!;

    private AbilityFilter _filter = AbilityFilter.All;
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
        _case = GetNode<PawnCase>("%Case");

        AddChild(_pictures);
        _click.Stream = GD.Load<AudioStream>($"{AssetFolders.Sounds}{SoundNames.ButtonPress}.wav");
        AddChild(_click);

        // As a tab, the menu draws the background and its own bar is the way out.
        var isTab = _navigator.Current != ScreenId.Loadout;
        GetNode<Control>("Background").Visible = !isTab;
        var back = GetNode<Button>("%Back");
        back.Visible = !isTab;
        back.Pressed += () => _navigator.Show(ScreenId.Home);

        GetNode<Button>("%RetryLoad").Pressed += Load;
        _case.CommanderPressed += () => ShowCommander(Commander!);
        _case.PlacePressed += OnPlacePressed;
        _case.StatusPressed += OnStatusPressed;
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

    public bool HandleBackButton()
    {
        if (_details.Visible) _details.Close();
        else if (_incoming is not null) SetIncoming(null);
        else return false;
        return true;
    }

    private CommanderDefinition? Commander => _editor.Commanders.FirstOrDefault(commander => commander.Id == _editor.Commander);

    private void Load() => _ = _editor.LoadAsync(_closed.Token);

    private void Render()
    {
        GetNode<Control>("%Content").Visible = _editor.IsLoaded;
        GetNode<Control>("%Message").Visible = !_editor.IsLoaded;
        GetNode<Label>("%MessageText").Text = _editor.LoadError is { } error ? "error." + error.Code : "loadout.loading";
        GetNode<Button>("%RetryLoad").Visible = _editor.LoadError is not null;
        if (!_editor.IsLoaded) return;

        FitFilters();
        RenderCase();
        RenderPawns();
        RenderCommanders();
    }

    private void RenderCase()
    {
        _case.ShowCommander(Commander, PictureOf(Commander));
        for (var slot = 0; slot < LoadoutEditor.SlotCount; slot++)
        {
            var pawn = _editor.Pawn(_editor.Slots[slot]);
            _case.ShowPawn(slot, pawn, PictureOf(pawn), highlighted: _incoming is not null);
        }

        if (_incoming is { } incoming)
        {
            var name = _texts.Translate(_editor.Pawn(incoming)!.NameKey);
            _case.ShowStatus(_texts.Translate("loadout.status.swap", name), ThemeVariations.AccentLabel, canPress: true, canCancel: true);
            return;
        }

        switch (_editor.SaveState)
        {
            case SaveState.Saved:
                _case.ShowStatus("loadout.status.saved", ThemeVariations.SuccessLabel, canPress: false);
                break;
            case SaveState.Saving:
                _case.ShowStatus("loadout.status.saving", ThemeVariations.SuccessLabel, canPress: false);
                break;
            case SaveState.Failed:
                _case.ShowStatus("loadout.status.failed", ThemeVariations.ErrorLabel, canPress: true);
                break;
            default:
                var missing = _editor.MissingPawns;
                _case.ShowStatus(
                    missing == 0 ? "loadout.status.missing_commander"
                    : missing == 1 ? "loadout.status.missing_pawn"
                    : _texts.Translate("loadout.status.missing_pawns", missing),
                    ThemeVariations.ErrorLabel, canPress: false);
                break;
        }
    }

    private void RenderPawns()
    {
        var grid = GetNode<Container>("%PawnGrid");
        Look.Clear(grid);
        foreach (var pawn in _editor.PawnsWith(_filter.Matches))
        {
            var card = CollectionCard.ForPawn(pawn, PictureOf(pawn), _editor.Owns(pawn.Id), _editor.SlotOf(pawn.Id) >= 0);
            card.Pressed += () => ShowPawn(pawn);
            AddClick(card);
            grid.AddChild(card);
        }
        GetNode<Control>("%NoPawns").Visible = grid.GetChildCount() == 0;
    }

    /// <summary>With a single commander, already in the lid, there is nothing to choose.</summary>
    private void RenderCommanders()
    {
        GetNode<Control>("%Commanders").Visible = _editor.Commanders.Count > 1 || Commander is null;
        var grid = GetNode<Container>("%CommanderGrid");
        Look.Clear(grid);
        foreach (var commander in _editor.Commanders)
        {
            var card = CollectionCard.ForCommander(
                commander, PictureOf(commander), _editor.Owns(commander.Id), _editor.Commander == commander.Id);
            card.Pressed += () => ShowCommander(commander);
            AddClick(card);
            grid.AddChild(card);
        }
    }

    private Texture2D? PictureOf(PawnDefinition? pawn) => pawn is null ? null : _pictures.Pawn(pawn.Id);

    private Texture2D? PictureOf(CommanderDefinition? commander) =>
        commander is null ? null : _pictures.Commander(commander.Id);

    private void OnPlacePressed(int slot)
    {
        if (_incoming is { } incoming)
        {
            _incoming = null;
            _editor.Place(incoming, slot);
        }
        else if (_editor.Pawn(_editor.Slots[slot]) is { } pawn)
        {
            ShowPawn(pawn);
        }
        else
        {
            ScrollTo(GetNode<Control>("%PawnsTitle"));
        }
    }

    private void OnStatusPressed()
    {
        if (_incoming is not null) SetIncoming(null);
        else _editor.RetrySave();
    }

    private void ShowPawn(PawnDefinition pawn)
    {
        SetIncoming(null);
        DetailsAction? action =
            !_editor.Owns(pawn.Id) ? null
            : _editor.SlotOf(pawn.Id) >= 0 ? new("loadout.action.remove", false, () => _editor.Remove(pawn.Id))
            : _editor.MissingPawns > 0 ? new("loadout.action.add", true, () => _editor.Add(pawn.Id))
            : new("loadout.action.swap", true, () => StartSwap(pawn.Id));
        _details.Open(pawn, PictureOf(pawn), _texts, action);
    }

    private void ShowCommander(CommanderDefinition commander)
    {
        SetIncoming(null);
        DetailsAction? action = _editor.Owns(commander.Id) && _editor.Commander != commander.Id
            ? new("loadout.action.choose", true, () => _editor.Choose(commander.Id))
            : null;
        _details.Open(commander, PictureOf(commander), _texts, action);
    }

    private void StartSwap(PawnTypeId pawn)
    {
        SetIncoming(pawn);
        ScrollTo(_case);
    }

    private void SetIncoming(PawnTypeId? pawn)
    {
        if (_incoming == pawn) return;
        _incoming = pawn;
        RenderCase();
    }

    private void ScrollTo(Control target)
    {
        var scroll = GetNode<ScrollContainer>("%Content");
        var top = target.GlobalPosition.Y - scroll.GlobalPosition.Y + scroll.ScrollVertical;
        CreateTween().TweenProperty(scroll, "scroll_vertical", (int)top - 16, ScrollSeconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    private void AddFilters()
    {
        var row = GetNode<Container>("%Filters");
        var group = new ButtonGroup();
        foreach (var filter in AbilityFilter.Kinds.Prepend(AbilityFilter.All))
        {
            var button = new TouchButton
            {
                Text = filter.NameKey,
                Icon = Look.Ui(filter.Icon),
                ThemeTypeVariation = ThemeVariations.FilterButton,
                CustomMinimumSize = new Vector2(0, 112),
                ToggleMode = true,
                ButtonGroup = group,
                ButtonPressed = filter == _filter,
                MouseFilter = MouseFilterEnum.Pass,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            button.AddThemeConstantOverride("h_separation", 8);
            button.Pressed += () =>
            {
                _filter = filter;
                RenderPawns();
            };
            row.AddChild(button);
        }
    }

    private void FitColumns()
    {
        foreach (var name in new[] { "%PawnGrid", "%CommanderGrid" })
        {
            var grid = GetNode<GridContainer>(name);
            var gap = grid.GetThemeConstant("h_separation");
            grid.Columns = Math.Clamp((int)(Size.X + gap) / (CollectionCard.Width + gap), Columns, MostColumns);
        }
    }

    /// <summary>One size for the whole row, the largest at which it is not wider than the case.</summary>
    private void FitFilters()
    {
        var row = GetNode<Container>("%Filters");
        var buttons = row.GetChildren().Cast<Button>().ToList();
        for (var size = FilterFont; size >= SmallestFilterFont; size--)
        {
            foreach (var button in buttons) button.AddThemeFontSizeOverride("font_size", size);
            if (row.GetCombinedMinimumSize().X <= _case.CustomMinimumSize.X) return;
        }
    }

    /// <summary>The menu does not add its own click to the buttons of a mounted tab.</summary>
    private void AddClick(BaseButton button) => button.ButtonDown += () => _click.Play();
}

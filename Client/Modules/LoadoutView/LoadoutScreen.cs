using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// The case with the loadouts of the player and the collection below, which scroll together.
/// Works as a whole screen and as a tab of the main menu.
/// </summary>
internal sealed partial class LoadoutScreen : Control, IScreen, IBackButtonHandler
{
    private const int Columns = 3;
    /// <summary>For unfolded phones and tablets.</summary>
    private const int MostColumns = 4;

    private const float ScrollSeconds = 0.3f;
    private const int SmallestFilterFont = 28;
    private const float SetRibbonWidth = 856;

    private readonly CancellationTokenSource _closed = new();
    private LoadoutEditor _editor = null!;
    private ILocalizer _texts = null!;
    private IScreenNavigator _navigator = null!;
    private readonly CharacterWindow _details = new() { Name = "Details" };
    private readonly NewItems _new = new() { Name = "New" };
    private PawnCase _case = null!;

    private AbilityFilter _filter = AbilityFilter.All;
    /// <summary><c>null</c> shows all sets.</summary>
    private PawnSetDefinition? _set;
    /// <summary>Pawn waiting for the player to point at the slot it should take.</summary>
    private PawnTypeId? _incoming;

    public void Initialize(IServiceProvider services)
    {
        _editor = new LoadoutEditor(services.GetRequiredService<ILoadoutClient>(), services.GetRequiredService<IEconomyClient>());
        var events = services.GetRequiredService<IClientEventBus>();
        _editor.Saved += loadout => events.Publish(new LoadoutSaved(loadout));
        _texts = services.GetRequiredService<ILocalizer>();
        _navigator = services.GetRequiredService<IScreenNavigator>();
    }

    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        _case = GetNode<PawnCase>("%Case");

        _details.Setup(_texts);
        AddChild(_details);
        _new.Setup(_texts);
        AddChild(_new);

        // As a tab, the menu draws the background and its own bar is the way out.
        var isTab = _navigator.Current != ScreenId.Loadout;
        GetNode<Control>("Background").Visible = !isTab;
        var back = GetNode<Button>("%Back");
        back.Visible = !isTab;
        GetNode<Control>("%Header").Visible = !isTab;
        if (isTab)
        {
            ItemRectChanged += FillStripAbove;
            FillStripAbove();
        }
        back.Pressed += () => _navigator.Show(ScreenId.Home);

        GetNode<ScreenMessage>("%Message").RetryPressed += Load;
        _case.CommanderPressed += () =>
        {
            if (Commander is { } commander) ShowCommander(commander);
            else ScrollTo(GetNode<Control>("%Commanders"));
        };
        _case.PlacePressed += OnPlacePressed;
        _case.StatusPressed += OnStatusPressed;
        _case.TabPressed += number =>
        {
            _incoming = null;
            _editor.Open(number);
        };
        AddFilters();

        Resized += FitColumns;
        FitColumns();
        _editor.Changed += Render;
        // The player may come back from the shop with a new pawn.
        VisibilityChanged += OnVisibilityChanged;
        Load();
    }

    public override void _ExitTree()
    {
        // A save that is still running finishes without the screen.
        _editor.Changed -= Render;
        VisibilityChanged -= OnVisibilityChanged;
        _closed.Cancel();
    }

    public override void _Notification(int what)
    {
        // Nodes translate plain keys themselves. The texts with numbers are made in Render.
        if (what == NotificationTranslationChanged && IsNodeReady()) Render();
    }

    public bool HandleBackButton()
    {
        if (_new.IsOpen) _new.Close();
        else if (_details.IsOpen) _details.Close();
        else if (_incoming is not null) SetIncoming(null);
        else return false;
        return true;
    }

    private CommanderDefinition? Commander => _editor.Commanders.FirstOrDefault(commander => commander.Id == _editor.Commander);

    private void Load() => _ = _editor.LoadAsync(_closed.Token);

    private void OnVisibilityChanged()
    {
        if (IsVisibleInTree()) _ = _editor.RefreshAsync(_closed.Token);
    }

    private void Render()
    {
        GetNode<Control>("%Content").Visible = _editor.IsLoaded;
        GetNode<ScreenMessage>("%Message").Show(_editor.IsLoaded, _editor.LoadError);
        if (!_editor.IsLoaded) return;

        if (GetNode("%SetFilters").GetChildCount() == 0) AddSetFilters();
        FitFilters();
        RenderCase();
        RenderPawns();
        RenderCommanders();
    }

    /// <summary>The list has no bar over it in a tab, so its cards slide under the camera instead of ending at a line.</summary>
    private void FillStripAbove()
    {
        var above = Math.Max(0, GlobalPosition.Y);
        GetNode<Control>("%Content").OffsetTop = -above;
        var page = GetNode<SpringPage>("%Content/Page");
        page.Top = Spacing.Parts + above;
        page.UpdateMinimumSize();
        page.QueueSort();
    }

    private void RenderCase()
    {
        // A single loadout, from a server that keeps no more, needs no tabs.
        _case.ShowTabs([.. Enumerable.Range(1, _editor.Count).Where(_ => _editor.Count > 1).Select(number => _texts.Translate("loadout.tab", number))], _editor.Number);
        _case.ShowCommander(Commander);
        for (var slot = 0; slot < LoadoutEditor.SlotCount; slot++)
        {
            var pawn = _editor.Pawn(_editor.Slots[slot]);
            _case.ShowPawn(slot, pawn, pawn is null ? null : SetOf(pawn)?.Id, highlighted: _incoming is not null);
        }

        if (_incoming is { } incoming)
        {
            var name = _texts.Translate(_editor.Pawn(incoming)!.NameKey);
            _case.ShowStatus(_texts.Translate("loadout.status.swap", name), ThemeVariations.AccentLabel, takesBar: true, canCancel: true);
            return;
        }

        switch (_editor.SaveState)
        {
            case SaveState.Saved:
            case SaveState.Saving:
                _case.HideStatus();
                break;
            case SaveState.Failed:
                _case.ShowStatus("loadout.status.failed", ThemeVariations.ErrorLabel, takesBar: true);
                break;
            default:
                var missing = _editor.MissingPawns;
                _case.ShowStatus(
                    missing == 0 ? "loadout.status.missing_commander"
                    : missing == 1 ? "loadout.status.missing_pawn"
                    : _texts.Translate("loadout.status.missing_pawns", missing),
                    ThemeVariations.ErrorLabel, takesBar: false);
                break;
        }
    }

    private void RenderPawns()
    {
        var grid = GetNode<Container>("%PawnGrid");
        Look.Clear(grid);
        foreach (var pawn in _editor.PawnsWith(_filter.Matches, _set))
        {
            var card = CollectionCard.ForPawn(pawn, SetOf(pawn)?.Id, StateOf(_editor.Owns(pawn.Id), _editor.SlotOf(pawn.Id) >= 0, _editor.PriceOf(pawn.Id)));
            card.Pressed += () => ShowPawn(pawn);
            grid.AddChild(card);
        }
        GetNode<Control>("%NoPawns").Visible = grid.GetChildCount() == 0;
        RenderSetHeader();
    }

    private void RenderSetHeader()
    {
        var header = GetNode<Control>("%SetHeader");
        header.Visible = _set is not null;
        if (_set is not { } set) return;
        Look.Clear(header);
        header.AddChild(Plates.Ribbon(set.NameKey, new Color(set.Color), $"{set.Pawns.Count(_editor.Owns)}/{PawnSetDefinition.Size}", SetRibbonWidth));
    }

    /// <summary>With a single commander, already in the case, there is nothing to choose.</summary>
    private void RenderCommanders()
    {
        GetNode<Control>("%Commanders").Visible = _editor.Commanders.Count > 1 || Commander is null;
        var grid = GetNode<Container>("%CommanderGrid");
        Look.Clear(grid);
        foreach (var commander in _editor.Commanders)
        {
            var card = CollectionCard.ForCommander(
                commander, StateOf(_editor.Owns(commander.Id), _editor.Commander == commander.Id, _editor.PriceOf(commander.Id)));
            card.Pressed += () => ShowCommander(commander);
            grid.AddChild(card);
        }
    }

    private CardState StateOf(bool isOwned, bool isChosen, Price? price) =>
        new(isOwned, isChosen, price, price is not null && _editor.Wallet is { } wallet && wallet.Crowns >= price.Crowns);

    private PawnSetDefinition? SetOf(PawnDefinition pawn) => _editor.Sets.FirstOrDefault(set => set.Pawns.Contains(pawn.Id));

    private void OnPlacePressed(int slot)
    {
        if (_incoming is { } incoming)
        {
            _incoming = null;
            if (_editor.Place(incoming, slot)) _case.JumpIn(slot);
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
        if (!_editor.Owns(pawn.Id))
        {
            _details.Open(pawn, SetOf(pawn), Offer(_editor.PriceOf(pawn.Id), currency => _editor.BuyAsync(pawn.Id, currency, _closed.Token), () => ShowNewPawn(pawn)));
            return;
        }
        CharacterAction action =
            _editor.SlotOf(pawn.Id) >= 0 ? new("loadout.action.remove", false, () => _editor.Remove(pawn.Id))
            : _editor.MissingPawns > 0 ? new("loadout.action.add", true, () => Add(pawn.Id))
            : new("loadout.action.swap", true, () => StartSwap(pawn.Id));
        _details.Open(pawn, SetOf(pawn), new CharacterOptions(action));
    }

    private void ShowCommander(CommanderDefinition commander)
    {
        SetIncoming(null);
        if (!_editor.Owns(commander.Id))
        {
            _details.Open(commander, Offer(_editor.PriceOf(commander.Id), currency => _editor.BuyAsync(commander.Id, currency, _closed.Token), () => _new.Open(new NewCharacters([], commander), onClosed: () => ShowCommander(commander))));
            return;
        }
        _details.Open(commander, new CharacterOptions(
            _editor.Commander == commander.Id ? new("loadout.action.remove", false, _editor.RemoveCommander) : new("loadout.action.choose", true, () => _editor.Choose(commander.Id))));
    }

    /// <summary>After it the window of the pawn comes back, now with what can be done with it.</summary>
    private void ShowNewPawn(PawnDefinition pawn)
    {
        var set = SetOf(pawn);
        _new.Open(new NewCharacters([pawn], Set: set, OwnedInSet: set?.Pawns.Count(_editor.Owns) ?? 0, CompletedSetRunes: _editor.CompletedSetRunes),
            onClosed: () => ShowPawn(pawn));
    }

    /// <param name="price"><c>null</c> when the character is not for sale, or the shop did not answer.</param>
    /// <param name="onBought">Shows the new character. The window gives way to it.</param>
    private CharacterOptions Offer(Price? price, Func<Currency, Task<Error?>> buy, Action onBought)
    {
        if (price is null || _editor.Wallet is not { } wallet) return new(Note: "ui.status.coming");
        return new(Payment: new Payment(price, wallet, Payment.Both, async currency =>
        {
            var error = await buy(currency);
            if (error is null && !_closed.IsCancellationRequested)
            {
                _details.CloseAfterPurchase();
                onBought();
            }
            return error;
        }));
    }

    private void Add(PawnTypeId pawn)
    {
        if (_editor.Add(pawn)) _case.JumpIn(_editor.SlotOf(pawn), wait: Motion.WindowSeconds);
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
        CreateTween().TweenProperty(scroll, "scroll_vertical", (int)(top - Spacing.Label - Math.Max(0, GlobalPosition.Y - scroll.GlobalPosition.Y)), ScrollSeconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    private void AddFilters()
    {
        var row = GetNode<Container>("%Filters");
        var group = new ButtonGroup();
        foreach (var filter in AbilityFilter.Kinds.Prepend(AbilityFilter.All))
        {
            // The word is enough, as for all sets, and five filters fit in one row.
            var button = Filter(filter.NameKey, filter == AbilityFilter.All ? null : filter.Icon, group, filter == _filter);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.Pressed += () =>
            {
                _filter = filter;
                RenderPawns();
            };
            row.AddChild(button);
        }
    }

    /// <summary>The sets come from the server, so their row is made after the first load.</summary>
    private void AddSetFilters()
    {
        GetNode<Control>("%SetRow").Visible = _editor.Sets.Count > 0;
        var group = new ButtonGroup();
        Add(null);
        foreach (var set in _editor.Sets) Add(set);

        void Add(PawnSetDefinition? set)
        {
            var button = Filter(set?.NameKey ?? "loadout.filter.all_sets", set is null ? null : UiNames.IconSet, group, set == _set);
            if (set is not null)
                foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
                    button.AddThemeColorOverride($"icon_{state}_color", new Color(set.Color));
            button.Pressed += () =>
            {
                _set = set;
                RenderPawns();
                GetNode<ScrollContainer>("%SetScroll").EnsureControlVisible(button);
            };
            GetNode("%SetFilters").AddChild(button);
        }
    }

    private static TouchButton Filter(string text, string? icon, ButtonGroup group, bool chosen)
    {
        var button = new TouchButton
        {
            Text = text,
            Icon = icon is null ? null : Look.Ui(icon),
            ThemeTypeVariation = ThemeVariations.FilterButton,
            CustomMinimumSize = new Vector2(0, 112),
            ToggleMode = true,
            ButtonGroup = group,
            ButtonPressed = chosen,
            MouseFilter = MouseFilterEnum.Pass,
            // The text starts at the same distance from the icon in every button.
            Alignment = HorizontalAlignment.Left,
        };
        button.AddThemeConstantOverride("h_separation", Spacing.Small);
        return button;
    }

    private void FitColumns()
    {
        _case.FitBand(Size.X);
        foreach (var name in new[] { "%PawnGrid", "%CommanderGrid" })
        {
            var grid = GetNode<GridContainer>(name);
            var gap = grid.GetThemeConstant("h_separation");
            grid.Columns = Math.Clamp((int)(Size.X + gap) / (CollectionCard.Width + gap), Columns, MostColumns);
            // The page keeps its width when a filter leaves fewer cards than one row.
            grid.CustomMinimumSize = new Vector2(grid.Columns * (CollectionCard.Width + gap) - gap, 0);
        }
    }

    /// <summary>One size for both rows, the largest at which the first one is not wider than the case.</summary>
    private void FitFilters()
    {
        var row = GetNode<Container>("%Filters");
        var buttons = row.GetChildren().Concat(GetNode("%SetFilters").GetChildren()).Cast<Button>().ToList();
        for (var size = TextSize.Small; size >= SmallestFilterFont; size--)
        {
            foreach (var button in buttons) button.AddThemeFontSizeOverride("font_size", size);
            if (row.GetCombinedMinimumSize().X <= _case.CustomMinimumSize.X) return;
        }
    }
}

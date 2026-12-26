using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Client.ProfileView;

/// <summary>The player's own profile: name, level, collection, statistics and the last matches in one list. Menu opens it over its tabs.</summary>
internal sealed partial class ProfileScreen : Control, IScreen, IBackButtonHandler
{
    private const float PlayerHeight = 328, StatHeight = 192, MatchHeight = 120, TabHeight = 110;
    /// <summary>The face of a framed block starts this much below its top and ends this much above its bottom.</summary>
    private const float FaceTop = 14, FaceBottom = 22;
    private const float Inset = Spacing.Loose;
    private const float LevelBar = 44, PlaceBar = 32, PlaceStep = 56;
    private static readonly (GameMode Mode, string Name)[] Modes =
        [(GameMode.Duel1v1, "profile.mode.duel"), (GameMode.FourPlayers, "profile.mode.four"), (GameMode.Friends, "profile.mode.friends"), (GameMode.BotMatch, "profile.mode.bots")];

    private readonly CancellationTokenSource _closed = new();
    private readonly NameWindow _name = new() { Name = "NameWindow" };
    private ProfileState _state = null!;
    private ProfileTexts _texts = null!;
    private IClientEventBus _events = null!;

    public void Initialize(IServiceProvider services)
    {
        _state = new ProfileState(services.GetRequiredService<IProfileClient>(), services.GetRequiredService<ILoadoutClient>(),
            services.GetRequiredService<IEconomyClient>(), services.GetService<TimeProvider>());
        _texts = new ProfileTexts(services.GetRequiredService<ILocalizer>());
        _events = services.GetRequiredService<IClientEventBus>();
    }

    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        _name.Setup(_texts, name => _state.ChangeNameAsync(name, _closed.Token));
        AddChild(_name);
        GetNode<ScreenMessage>("%Message").RetryPressed += Load;
        GetNode<Button>("%Back").Pressed += Leave;
        _state.Changed += Render;
        // Every opening shows the newest numbers.
        VisibilityChanged += OnVisibilityChanged;
        Load();
    }

    public override void _ExitTree()
    {
        _state.Changed -= Render;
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
        if (!_name.Visible) return false;
        _name.Close();
        return true;
    }

    private void Load() => _ = _state.LoadAsync(_closed.Token);

    private void Leave() => _events.Publish(new TabRequested(ScreenId.Home));

    private void OnVisibilityChanged()
    {
        if (!IsVisibleInTree()) return;
        GetNode<ScrollContainer>("%List").ScrollVertical = 0;
        Load();
    }

    private void Render()
    {
        GetNode<Control>("%List").Visible = _state.IsLoaded;
        GetNode<ScreenMessage>("%Message").Show(_state.IsLoaded, _state.LoadError);
        if (!_state.IsLoaded) return;

        var column = GetNode<Container>("%Column");
        Look.Clear(column);
        column.AddChild(PlayerCard());
        column.AddChild(Section("Collection", "profile.collection", CollectionRow()));
        column.AddChild(Section("Matches", "profile.matches", ModeTabs(), MatchBlocks()));
        column.AddChild(Section("Board", "profile.board", BoardRow()));
        column.AddChild(Section("Favorites", "profile.favorites", Favorites()));
        column.AddChild(Section("Recent", "profile.recent", RecentMatches()));
    }

    private Control PlayerCard()
    {
        const float avatar = 160, buttonWidth = 216;
        const float right = Spacing.ScreenContent - Inset, bottom = PlayerHeight - FaceBottom;
        const float space = (bottom - FaceTop - avatar - LevelBar) / 3;
        const float avatarTop = FaceTop + space, barTop = bottom - space - LevelBar;
        const float textLeft = Inset + avatar + Spacing.Parts, buttonLeft = right - buttonWidth;

        var card = Block("Player", Spacing.ScreenContent, PlayerHeight);
        var picture = new Avatar { Name = "Avatar", Position = new Vector2(Inset, avatarTop), Size = Vector2.One * avatar };
        card.AddChild(picture);
        picture.Ready += () => picture.Show(_state.Profile.DisplayName);

        var (nameHeight, dateHeight) = (Look.LetterHeight(TextSize.Heading), Look.LetterHeight(TextSize.Note));
        var top = avatarTop + (avatar - nameHeight - Spacing.Parts - dateHeight) / 2;
        var name = Look.Letters(_state.Profile.DisplayName, ThemeVariations.HeadingLabel, textLeft, top, buttonLeft - Spacing.Parts - textLeft, TextSize.Heading);
        name.Name = "PlayerName";
        name.Ready += () => Look.Fit(name, TextSize.Heading);
        card.AddChild(name);
        card.AddChild(Look.Letters(_texts.Since(_state.Profile.JoinedAt), ThemeVariations.NoteLabel, textLeft, top + nameHeight + Spacing.Parts, right - textLeft, TextSize.Note));

        var change = new TouchButton { Name = "ChangeName", Text = "profile.change", FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Pass, Position = new Vector2(buttonLeft, avatarTop), Size = new Vector2(buttonWidth, TabHeight) };
        change.Pressed += () => _name.Open(_state.Profile.DisplayName, _state.NameBlockedFor);
        card.AddChild(change);

        var level = _state.Level;
        var (levelText, points) = (_texts.Level(level.Level), _texts.LevelPoints(level));
        var levelWidth = Look.WidthOf(levelText, ThemeVariations.SubheadingLabel, TextSize.Subheading);
        var pointsWidth = Look.WidthOf(points, "Label", TextSize.Text);
        var levelLabel = Letters(levelText, ThemeVariations.SubheadingLabel, Inset, levelWidth, TextSize.Subheading);
        levelLabel.AddThemeColorOverride("font_color", UiColors.Amber);
        card.AddChild(levelLabel);
        card.AddChild(new ValueBar(level.PointsNeeded == 0 ? 1 : (float)level.Points / level.PointsNeeded, UiColors.Amber)
        {
            Name = "LevelBar", Position = new Vector2(Inset + levelWidth + Spacing.Parts, barTop),
            Size = new Vector2(right - Inset - levelWidth - pointsWidth - Spacing.Parts * 2, LevelBar),
        });
        var pointsLabel = Letters(points, "Label", right - pointsWidth, pointsWidth, TextSize.Text);
        pointsLabel.Name = "LevelPoints";
        card.AddChild(pointsLabel);
        return card;

        static Label Letters(string text, string variation, float x, float width, int size) =>
            Look.Letters(text, variation, x, barTop + (LevelBar - Look.LetterHeight(size)) / 2, width, size);
    }

    private HBoxContainer CollectionRow()
    {
        var owned = _state.Collection;
        return Stats(($"{owned.Pawns}/{owned.AllPawns}", "profile.collection.pawns"), ($"{owned.Commanders}/{owned.AllCommanders}", "profile.collection.commanders"));
    }

    private HBoxContainer BoardRow()
    {
        var board = _state.Statistics.Board;
        return Stats((_texts.Number(board.Captured), "profile.board.captured"), (_texts.Number(board.Lost), "profile.board.lost"), (_texts.Number(board.Home), "profile.board.home"));
    }

    private HBoxContainer ModeTabs()
    {
        var row = Row();
        row.Name = "Modes";
        var group = new ButtonGroup();
        foreach (var (mode, name) in Modes)
        {
            var tab = new TouchButton
            {
                Name = mode.ToString(), Text = name, ThemeTypeVariation = ThemeVariations.FilterButton, CustomMinimumSize = new Vector2(Width(Modes.Length), TabHeight),
                MouseFilter = MouseFilterEnum.Pass, FocusMode = FocusModeEnum.None, ToggleMode = true, ButtonGroup = group, ButtonPressed = _state.Mode == mode,
            };
            tab.AddThemeFontSizeOverride("font_size", TextSize.Button);
            tab.Pressed += () =>
            {
                _state.Mode = mode;
                var old = FindChild("MatchBlocks", owned: false);
                var section = old.GetParent();
                section.RemoveChild(old);
                old.QueueFree();
                section.AddChild(MatchBlocks());
            };
            row.AddChild(tab);
        }
        return row;
    }

    private VBoxContainer MatchBlocks()
    {
        var matches = _state.Matches;
        var blocks = Column(Spacing.Parts);
        blocks.Name = "MatchBlocks";
        blocks.AddChild(Stats((_texts.Number(matches.Played), "profile.matches.played"), (_texts.Number(matches.Won), "profile.matches.won"),
            ($"{ProfileState.Percent(matches.Won, matches.Played)}%", "profile.matches.percent")));
        blocks.AddChild(Stats((_texts.Number(matches.Streak), "profile.matches.streak"), (_texts.Number(matches.BestStreak), "profile.matches.best_streak")));
        if (matches.Mode == GameMode.FourPlayers) blocks.AddChild(Places(matches));
        return blocks;
    }

    /// <summary>How often each place was taken, as bars whose lengths add up to a whole one.</summary>
    private Control Places(ModeStatistics matches)
    {
        const int count = 4;
        const float height = FaceTop + Spacing.Loose * 2 + PlaceStep * (count - 1) + PlaceBar + FaceBottom;
        var panel = Block("Places", Spacing.ScreenContent, height);
        var nameWidth = Enumerable.Range(1, count).Max(place => Look.WidthOf(_texts.PlaceName(place), ThemeVariations.NoteLabel, TextSize.Note));
        var values = Enumerable.Range(0, count).Select(index => index < matches.Places.Count ? matches.Places[index] : 0).ToArray();
        var valueWidth = values.Max(value => Look.WidthOf(_texts.Number(value), ThemeVariations.BalanceLabel, TextSize.Text));
        for (var index = 0; index < count; index++)
        {
            var top = FaceTop + Spacing.Loose + PlaceStep * index;
            const float right = Spacing.ScreenContent - Inset;
            panel.AddChild(Look.Letters(_texts.PlaceName(index + 1), ThemeVariations.NoteLabel, Inset, TextTop(TextSize.Note), nameWidth, TextSize.Note));
            panel.AddChild(new ValueBar(matches.Played == 0 ? 0 : (float)values[index] / matches.Played, index == 0 ? UiColors.Amber : UiColors.Violet)
            {
                Position = new Vector2(Inset + nameWidth + Spacing.Parts, top), Size = new Vector2(right - valueWidth - Inset - nameWidth - Spacing.Parts * 2, PlaceBar),
            });
            panel.AddChild(Look.Letters(_texts.Number(values[index]), ThemeVariations.BalanceLabel, right - valueWidth, TextTop(TextSize.Text), valueWidth, TextSize.Text, HorizontalAlignment.Right));

            float TextTop(int size) => top + (PlaceBar - Look.LetterHeight(size)) / 2;
        }
        return panel;
    }

    private HBoxContainer Favorites()
    {
        var (statistics, row) = (_state.Statistics, Row());
        var width = Width(3);
        var (often, best, commander) = (_state.Find(statistics.MostPlayedPawn?.Pawn), _state.Find(statistics.BestPawn?.Pawn), _state.Find(statistics.MostPlayedCommander?.Commander));
        Add("MostPlayedPawn", often is null ? null : CharacterCard.ForPawn(often, _state.SetOf(often.Id), width), "profile.favorites.pawn", _texts.Matches(statistics.MostPlayedPawn?.Matches));
        Add("BestPawn", best is null ? null : CharacterCard.ForPawn(best, _state.SetOf(best.Id), width), "profile.favorites.best", _texts.Wins(statistics.BestPawn?.WinPercent));
        Add("MostPlayedCommander", commander is null ? null : CharacterCard.ForCommander(commander, width), "profile.favorites.commander", _texts.Matches(statistics.MostPlayedCommander?.Matches));
        return row;

        void Add(string name, CharacterCard? card, string title, string detail)
        {
            var height = CharacterCard.HeightFor(width);
            var (titleTop, detailTop) = (height + Spacing.Parts, height + Spacing.Parts + Look.LetterHeight(TextSize.Note) + Spacing.Parts);
            // The last letters may reach below their line.
            var place = new Control { Name = name, CustomMinimumSize = new Vector2(width, detailTop + Look.LetterHeight(TextSize.Note) + Spacing.Small), MouseFilter = MouseFilterEnum.Ignore };
            place.AddChild(card ?? (Control)Look.Picture(Look.Ui(UiNames.CardSlot), new Rect2(0, 0, width, height)));
            // The longest title is a little wider than its card, so it takes half of the gap on both sides.
            place.AddChild(Look.Letters(Tr(title), ThemeVariations.AccentLabel, -Spacing.Parts / 2f, titleTop, width + Spacing.Parts, TextSize.Note, HorizontalAlignment.Center));
            place.AddChild(Look.Letters(detail, ThemeVariations.NoteLabel, 0, detailTop, width, TextSize.Note, HorizontalAlignment.Center));
            row.AddChild(place);
        }
    }

    private VBoxContainer RecentMatches()
    {
        var rows = Column(Spacing.Label);
        rows.Name = "Rows";
        foreach (var match in _state.Statistics.Recent) rows.AddChild(MatchRow(match));
        if (rows.GetChildCount() > 0) return rows;

        var empty = Block("NoMatches", Spacing.ScreenContent, MatchHeight, ThemeVariations.QuietBlockPanel);
        empty.AddChild(InRow("profile.recent.none", ThemeVariations.NoteLabel, 0, Spacing.ScreenContent, TextSize.Text, HorizontalAlignment.Center, isKey: true));
        rows.AddChild(empty);
        return rows;
    }

    private Control MatchRow(PlayedMatch match)
    {
        const float mode = 152, duration = 408, points = 584, date = 752;
        const float right = Spacing.ScreenContent - Inset;
        var isWon = match.Place == 1;
        var row = Block("Match", Spacing.ScreenContent, MatchHeight, isWon ? ThemeVariations.BlockPanel : ThemeVariations.QuietBlockPanel);
        var place = InRow(_texts.Place(match.Place), ThemeVariations.SubheadingLabel, Inset, mode - Inset, TextSize.Strong);
        if (isWon) place.AddThemeColorOverride("font_color", UiColors.Amber);
        row.AddChild(place);
        row.AddChild(InRow(_texts.ModeName(match), "Label", mode, duration - mode, TextSize.Text));
        row.AddChild(InRow(_texts.Duration(match.DurationSeconds), ThemeVariations.NoteLabel, duration, points - duration, TextSize.Note));
        if (match.Points is { } earned)
            row.AddChild(InRow(_texts.Points(earned), earned > 0 ? ThemeVariations.AccentLabel : ThemeVariations.NoteLabel, points, date - points, TextSize.Note));
        row.AddChild(InRow(_texts.Day(match.EndedAt), ThemeVariations.NoteLabel, date, right - date, TextSize.Note, HorizontalAlignment.Right));
        return row;
    }

    /// <summary>A text with its letters in the middle of the face of a row.</summary>
    private static Label InRow(string text, string variation, float x, float width, int size, HorizontalAlignment align = HorizontalAlignment.Left, bool isKey = false)
    {
        var label = Look.Letters(text, variation, x, (FaceTop + MatchHeight - FaceBottom - Look.LetterHeight(size)) / 2, width, size, align);
        if (isKey) label.AutoTranslateMode = AutoTranslateModeEnum.Inherit;
        return label;
    }

    private static HBoxContainer Stats(params (string Number, string Name)[] stats)
    {
        const float gap = Spacing.Parts;
        var row = Row();
        var width = Width(stats.Length);
        var (number, label) = (Look.LetterHeight(TextSize.Window), Look.LetterHeight(TextSize.Note));
        var top = (FaceTop + StatHeight - FaceBottom - number - gap - label) / 2;
        foreach (var (value, name) in stats)
        {
            var block = Block(name[(name.LastIndexOf('.') + 1)..], width, StatHeight);
            var amount = Look.Letters(value, ThemeVariations.HeadingLabel, 0, top, width, TextSize.Window, HorizontalAlignment.Center);
            amount.Name = "Number";
            amount.AddThemeColorOverride("font_color", UiColors.Amber);
            block.AddChild(amount);
            var note = Look.Letters(name, ThemeVariations.NoteLabel, 0, top + number + gap, width, TextSize.Note, HorizontalAlignment.Center);
            note.AutoTranslateMode = AutoTranslateModeEnum.Inherit;
            block.AddChild(note);
            row.AddChild(block);
        }
        return row;
    }

    private static Panel Block(string name, float width, float height, string variation = ThemeVariations.BlockPanel)
    {
        var block = Look.Plate(variation, new Rect2(0, 0, width, height));
        (block.Name, block.CustomMinimumSize) = (name, new Vector2(width, height));
        return block;
    }

    private static VBoxContainer Section(string name, string titleKey, params Control[] parts)
    {
        var section = Column(Spacing.Parts);
        section.Name = name;
        section.AddChild(new SectionHeading { Name = "Title", Text = titleKey });
        foreach (var part in parts) section.AddChild(part);
        return section;
    }

    private static VBoxContainer Column(int separation)
    {
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(Spacing.ScreenContent, 0) };
        column.AddThemeConstantOverride("separation", separation);
        return column;
    }

    private static HBoxContainer Row()
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Parts);
        return row;
    }

    /// <summary>Width of one of several equal things in a row.</summary>
    private static float Width(int count) => (Spacing.ScreenContent - Spacing.Parts * (count - 1)) / (float)count;
}

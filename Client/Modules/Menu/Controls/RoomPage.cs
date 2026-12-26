using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.Menu;

/// <summary>
/// The room for a match with friends, in the place of the Battle tab: its code, the four places and the button to be ready or to start.
/// The sizes are for a 1080x2400 and a 1080x1720 screen without the tab bar.
/// </summary>
internal sealed partial class RoomPage : DesignedPage
{
    private const float LeaveWidth = 216, LeaveHeight = 96, CodeHeight = 192, CopyWidth = 312, CopyHeight = 112;
    private const double CopiedSeconds = 2;
    private const float ButtonPulse = 1.05f;
    private static readonly string[] OtherFrames = [ThemeVariations.RedAvatarPanel, ThemeVariations.GreenAvatarPanel, ThemeVariations.AvatarPanel];

    private Label _code = null!;
    private readonly TouchButton _copy = new() { Name = "CopyCode", FocusMode = FocusModeEnum.None };
    private readonly VBoxContainer _places = new() { Name = "Places", MouseFilter = MouseFilterEnum.Ignore };
    private readonly ActionButton _main = new() { Name = "RoomMain", FocusMode = FocusModeEnum.None };
    private readonly Label _note = new() { Name = "RoomNote", HorizontalAlignment = HorizontalAlignment.Center };
    private Room? _room;
    private PlayerId? _own;
    private bool _lacksLoadout;
    private int _copies;
    private readonly Motion _mainMotion = new(), _copyMotion = new();

    public event Action? LeavePressed, StartPressed, LoadoutNeeded;
    public event Action<bool>? ReadyPressed;
    public event Action<int>? BotsChosen;
    public event Action<PlayerId>? RemovePressed;

    protected override (float Tall, float Short) Heights => (2150, 1470);

    protected override IReadOnlyDictionary<string, Place> Places { get; } = new Dictionary<string, Place>
    {
        ["Code"] = new(new(Spacing.ScreenEdge, 208, Spacing.ScreenContent, CodeHeight), new(Spacing.ScreenEdge, 176, Spacing.ScreenContent, CodeHeight), 0.1f),
        ["Places"] = new(new(Spacing.ScreenEdge, 472, Spacing.ScreenContent, 1048), new(Spacing.ScreenEdge, 392, Spacing.ScreenContent, 712), 0.5f),
        // As high above the tab bar as the button to play.
        ["RoomMain"] = new(new(200, 1744, 680, 206), new(200, 1136, 680, 206), 0.9f),
        ["RoomNote"] = new(new(40, 1968, 1000, 54), new(40, 1352, 1000, 54), 0.9f),
    };

    private bool IsOwner => _room is { } room && room.Owner == _own;

    public override void _Ready()
    {
        var header = new ScreenHeader { Name = "Header", Title = "menu.room.title" };
        AddChild(header);
        var leave = new TouchButton { Name = "LeaveRoom", Text = "menu.room.leave", FocusMode = FocusModeEnum.None };
        header.AddChild(leave);
        leave.SetAnchorsPreset(LayoutPreset.CenterTop);
        (leave.OffsetLeft, leave.OffsetTop) = (Spacing.ScreenContent / 2f - LeaveWidth, Spacing.Label);
        (leave.OffsetRight, leave.OffsetBottom) = (Spacing.ScreenContent / 2f, Spacing.Label + LeaveHeight);
        leave.Pressed += () => LeavePressed?.Invoke();

        AddChild(CodeBlock());
        _places.AddThemeConstantOverride("separation", Spacing.Parts);
        AddChild(_places);
        AddChild(_main);
        AddChild(_note);
        AddChild(_mainMotion);
        AddChild(_copyMotion);
        _main.Activated += () =>
        {
            if (IsOwner) StartPressed?.Invoke();
            else ReadyPressed?.Invoke(!IsReady());
        };
        _main.Refused += () =>
        {
            if (_lacksLoadout) LoadoutNeeded?.Invoke();
            else Refusal.Point(_note);
        };
    }

    /// <param name="own">The player who looks at it.</param>
    /// <param name="missing">What the player's loadout lacks, already translated, or <c>null</c>.</param>
    public void Show(Room room, PlayerId? own, string? missing, Error? error)
    {
        // The same room may come again, for example with another error. Only what has changed moves, and nothing in a room that has just opened.
        var before = _room?.Code == room.Code ? _room : null;
        (_room, _own, _lacksLoadout) = (room, own, missing is not null);
        _code.Text = room.Code;
        Look.Clear(_places);
        var others = 0;
        for (var place = 0; place < Room.Places; place++)
        {
            var bot = place - room.Members.Count;
            _places.AddChild(bot < 0 ? MemberRow(room.Members[place], place, room.Members[place].Player.Player == own ? "" : OtherFrames[others++ % OtherFrames.Length]) : bot < room.Bots ? BotRow(room.Bots) : FreeRow(room.Bots));
        }
        ShowMain(room, missing, error);
        if (before is not null) Animate(before, room);
    }

    /// <summary>The player has left, so the next room is a new one, also with the same code.</summary>
    public void Forget() => _room = null;

    private void Animate(Room before, Room now)
    {
        var (hasJoined, isReady) = (false, false);
        for (var place = 0; place < now.Members.Count; place++)
        {
            var member = now.Members[place];
            var old = before.Members.FirstOrDefault(m => m.Player.Player == member.Player.Player);
            if (old is null)
            {
                Row(place).Arrive();
                hasJoined = true;
            }
            else if (member.State == RoomMemberState.Ready && old.State == RoomMemberState.NotReady)
            {
                Row(place).Cheer();
                isReady = true;
            }
        }
        for (var bot = before.Bots; bot < now.Bots; bot++) Row(now.Members.Count + bot).Arrive();
        if (hasJoined) UiSound.Play(this, SoundNames.PlayerJoined);
        else if (isReady) UiSound.Play(this, SoundNames.PlayerReady);
        if (IsOwner && now.CanStart && !before.CanStart) _mainMotion.Pulse(_main, ButtonPulse);

        RoomRow Row(int place) => _places.GetChild<RoomRow>(place);
    }

    private void ShowMain(Room room, string? missing, Error? error)
    {
        var takesBack = !IsOwner && IsReady();
        _main.Text = IsOwner ? "menu.room.start" : takesBack ? "menu.room.not_ready" : "menu.room.ready";
        // What the player has already done is not the most important thing any more.
        _main.ThemeTypeVariation = takesBack ? "" : ThemeVariations.PrimaryLargeButton;
        if (takesBack) _main.AddThemeFontSizeOverride("font_size", TextSize.Heading);
        else _main.RemoveThemeFontSizeOverride("font_size");
        _main.IsBlocked = _lacksLoadout && !takesBack || IsOwner && !room.CanStart;
        QueueSort();

        var problem = error is not null ? $"error.{error.Code}" : takesBack ? null : missing;
        _note.ThemeTypeVariation = problem is null ? ThemeVariations.NoteLabel : ThemeVariations.ErrorLabel;
        _note.Text = problem ?? (IsOwner, room.CanStart) switch
        {
            (true, true) => "menu.room.can_start",
            (true, false) => room.Members.Count < Room.MinPlayers ? "menu.room.needs_players" : "menu.room.waits_for_ready",
            (false, _) => takesBack ? "menu.room.waits_for_owner" : "menu.room.not_ready_yet",
        };
    }

    private bool IsReady() => _room?.Members.FirstOrDefault(m => m.Player.Player == _own)?.State == RoomMemberState.Ready;

    private Panel CodeBlock()
    {
        const float face = CodeHeight - RoomRow.FaceTop - RoomRow.FaceBottom, copyLeft = Spacing.ScreenContent - Spacing.Loose - CopyWidth;
        const float width = copyLeft - Spacing.Parts - Spacing.Loose;
        var block = new Panel { Name = "Code", ThemeTypeVariation = ThemeVariations.BlockPanel, MouseFilter = MouseFilterEnum.Ignore };
        var (note, code) = (Look.LetterHeight(TextSize.Note), Look.LetterHeight(TextSize.Strong));
        var top = RoomRow.FaceTop + (face - note - Spacing.Parts - code) / 2;
        var name = Look.Letters("menu.room.code", ThemeVariations.NoteLabel, Spacing.Loose, top, width, TextSize.Note);
        name.AutoTranslateMode = AutoTranslateModeEnum.Inherit;
        block.AddChild(name);
        _code = Look.Letters("", ThemeVariations.HeadingLabel, Spacing.Loose, top + note + Spacing.Parts, width, TextSize.Strong);
        _code.Name = "RoomCode";
        _code.AddThemeColorOverride("font_color", UiColors.Amber);
        block.AddChild(_code);
        _copy.Text = "menu.room.copy";
        (_copy.Position, _copy.Size) = (new Vector2(copyLeft, RoomRow.FaceTop + (face - CopyHeight) / 2), new Vector2(CopyWidth, CopyHeight));
        _copy.Pressed += Copy;
        block.AddChild(_copy);
        return block;
    }

    private void Copy()
    {
        if (_room is null) return;
        DisplayServer.ClipboardSet(_room.Code);
        _copy.Text = "menu.room.copied";
        _copyMotion.Pulse(_copy, ButtonPulse);
        var copy = ++_copies;
        GetTree().CreateTimer(CopiedSeconds).Timeout += () =>
        {
            if (copy == _copies && IsInstanceValid(_copy)) _copy.Text = "menu.room.copy";
        };
    }

    /// <param name="frame">Of the picture of another player. The own one is always blue.</param>
    private RoomRow MemberRow(RoomMember member, int place, string frame)
    {
        var player = member.Player;
        var isOwner = player.Player == _room!.Owner;
        var (state, look) = member.State switch
        {
            RoomMemberState.Playing => ("menu.room.state.playing", ThemeVariations.NoteLabel),
            RoomMemberState.Away => ("menu.room.state.away", ThemeVariations.ErrorLabel),
            _ when isOwner => ("menu.room.state.owner", ThemeVariations.AccentLabel),
            RoomMemberState.Ready => ("menu.room.state.ready", ThemeVariations.SuccessLabel),
            _ => ("menu.room.state.not_ready", ThemeVariations.NoteLabel),
        };
        var row = new RoomRow($"Place{place + 1}", isFree: false);
        row.AddPlayer(player.DisplayName, player.Player == _own ? ThemeVariations.BlueAvatarPanel : frame, state, look);
        if (IsOwner && !isOwner) row.AddCross("Remove", () => RemovePressed?.Invoke(player.Player));
        return row;
    }

    private RoomRow BotRow(int bots)
    {
        var row = new RoomRow("Bot", isFree: false);
        row.AddPlayer("Bot", ThemeVariations.AvatarPanel, "menu.room.state.bot", ThemeVariations.NoteLabel, isBot: true);
        if (IsOwner) row.AddCross("RemoveBot", () => BotsChosen?.Invoke(bots - 1));
        return row;
    }

    private RoomRow FreeRow(int bots)
    {
        var row = new RoomRow("Free", isFree: true);
        row.AddFree();
        if (IsOwner) row.AddButton("AddBot", "menu.room.add_bot", () => BotsChosen?.Invoke(bots + 1));
        return row;
    }
}

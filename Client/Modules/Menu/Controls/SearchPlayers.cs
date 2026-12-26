using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>The players who already wait for the same match, and the free places.</summary>
internal sealed partial class SearchPlayers : Control
{
    private const int Side = 128, Mark = 72, Gap = Spacing.Parts;

    private static readonly string[] Avatars = [ThemeVariations.BlueAvatarPanel, ThemeVariations.RedAvatarPanel, ThemeVariations.GreenAvatarPanel];

    private readonly List<Control> _players = [];
    private IReadOnlyList<string> _names = [];
    private IReadOnlyList<bool> _ready = [];
    private readonly Label _count = new()
    {
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
        HorizontalAlignment = HorizontalAlignment.Center,
        Position = new Vector2(0, Side + 10),
        MouseFilter = MouseFilterEnum.Ignore,
    };
    private int _needed;

    public override void _Ready()
    {
        _count.AddThemeFontSizeOverride("font_size", TextSize.Text);
        AddChild(_count);
        Resized += () => { Arrange(); QueueRedraw(); };
    }

    /// <param name="names">The player's own name first.</param>
    /// <param name="ready">Who of them agreed to start now. Empty while it is not offered.</param>
    public void ShowPlayers(IReadOnlyList<string> names, int needed, IReadOnlyList<bool> ready)
    {
        var known = _names.ToList();
        var hasJoined = false;
        foreach (var old in _players) old.QueueFree();
        _players.Clear();
        foreach (var (name, avatar) in names.Zip(Avatars))
        {
            var player = new Avatar { Size = Vector2.One * Side };
            AddChild(player);
            player.Show(name, frame: avatar);
            if (ready.ElementAtOrDefault(_players.Count))
            {
                var mark = Look.Picture(Look.Ui(UiNames.IconCheck), new Rect2(Vector2.One * (Side - Mark * 0.75f), Vector2.One * Mark));
                player.AddChild(mark);
                if (!HadAgreed(name)) JumpIn(player, mark);
            }
            // The player is there from the start, so only the others arrive.
            if (!known.Remove(name) && _players.Count > 0)
            {
                JumpIn(player, player);
                hasJoined = true;
            }
            _players.Add(player);
        }
        if (hasJoined) UiSound.Play(this, SoundNames.PlayerJoined);
        (_names, _ready) = (names, ready);
        _needed = needed;
        _count.Text = string.Format(Tr("menu.search.players"), names.Count, needed);
        Arrange();
        QueueRedraw();
    }

    /// <summary>A new search begins, and nobody from the last one is still here.</summary>
    public void Forget() => (_names, _ready) = ([], []);

    private bool HadAgreed(string name) => _names.Zip(_ready).Any(old => old.First == name && old.Second);

    private static void JumpIn(Control owner, Control thing)
    {
        // It goes away together with the player.
        var motion = new Motion();
        owner.AddChild(motion);
        motion.Play(Motion.PageSeconds, t => Motion.Arrive(thing, t));
    }

    public override void _Draw()
    {
        const float inset = 6, cut = 28, end = Side - inset;
        for (var i = _players.Count; i < _needed; i++)
        {
            Vector2[] corners =
            [
                new(inset + cut, inset), new(end - cut, inset), new(end, inset + cut), new(end, end - cut),
                new(end - cut, end), new(inset + cut, end), new(inset, end - cut), new(inset, inset + cut),
            ];
            for (var c = 0; c < corners.Length; c++) corners[c] += new Vector2(LeftOf(i), 0);
            DrawColoredPolygon(corners, UiColors.Shade);
            for (var c = 0; c < corners.Length; c++)
                DrawDashedLine(corners[c], corners[(c + 1) % corners.Length], UiColors.Quiet, 6, 13);
        }
    }

    private float LeftOf(int index) => (Size.X - _needed * Side - (_needed - 1) * Gap) / 2 + index * (Side + Gap);

    private void Arrange()
    {
        for (var i = 0; i < _players.Count; i++) _players[i].Position = new Vector2(LeftOf(i), 0);
        _count.Size = new Vector2(Size.X, 60);
    }
}

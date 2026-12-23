using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>The players who already wait for the same match, and the free places.</summary>
internal sealed partial class SearchPlayers : Control
{
    private const int Side = 128, Gap = 28;
    /// <summary>The avatars are drawn for this size, so they are enlarged together with their frame.</summary>
    private const float Drawn = 114;

    private static readonly string[] Avatars = [ThemeVariations.BlueAvatarPanel, ThemeVariations.RedAvatarPanel, ThemeVariations.GreenAvatarPanel];

    private readonly List<Control> _players = [];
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
        _count.AddThemeFontSizeOverride("font_size", 46);
        AddChild(_count);
        Resized += () => { Arrange(); QueueRedraw(); };
    }

    /// <param name="names">The player's own name first.</param>
    public void ShowPlayers(IReadOnlyList<string> names, int needed)
    {
        foreach (var old in _players) old.QueueFree();
        _players.Clear();
        foreach (var (name, avatar) in names.Zip(Avatars))
        {
            var panel = new PanelContainer { ThemeTypeVariation = avatar, MouseFilter = MouseFilterEnum.Ignore };
            var letter = new Label
            {
                Text = name.Length > 0 ? name[..1].ToUpperInvariant() : "",
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                ThemeTypeVariation = ThemeVariations.SubheadingLabel,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            letter.AddThemeFontSizeOverride("font_size", 62);
            panel.AddChild(letter);
            AddChild(panel);
            _players.Add(panel);
        }
        _needed = needed;
        _count.Text = string.Format(Tr("menu.search.players"), names.Count, needed);
        Arrange();
        QueueRedraw();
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
            DrawColoredPolygon(corners, new Color("2a1b47b3"));
            for (var c = 0; c < corners.Length; c++)
                DrawDashedLine(corners[c], corners[(c + 1) % corners.Length], new Color("a98bdc"), 6, 13);
        }
    }

    private float LeftOf(int index) => (Size.X - _needed * Side - (_needed - 1) * Gap) / 2 + index * (Side + Gap);

    private void Arrange()
    {
        for (var i = 0; i < _players.Count; i++)
        {
            _players[i].Position = new Vector2(LeftOf(i), 0);
            _players[i].Size = Vector2.One * Drawn;
            _players[i].Scale = Vector2.One * (Side / Drawn);
        }
        _count.Size = new Vector2(Size.X, 60);
    }
}

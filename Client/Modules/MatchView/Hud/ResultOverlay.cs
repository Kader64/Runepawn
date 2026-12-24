using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Hud;

internal enum ResultLook
{
    Victory,
    /// <summary>All pawns are home, but not as the first.</summary>
    Place,
    Defeat,
}

/// <summary>
/// The end of a match that somebody has won: pawns on the podium and how many pawns every player brought home.
/// The design exists for a tall and for a short screen, and heights between them are interpolated.
/// </summary>
internal sealed partial class ResultOverlay : Control
{
    private const float DesignWidth = 1080, Tall = 2400, Short = 1800;
    /// <summary>The frame of the large button needs more height than this button has, so the whole button is made smaller.</summary>
    private const float ButtonScale = 0.8f;

    private readonly TextureRect _background = Picture(TextureRect.StretchModeEnum.KeepAspectCovered);
    private readonly TextureRect _rays = Picture(TextureRect.StretchModeEnum.KeepAspectCentered);
    /// <summary>Everything that has to stay in the safe area, in the size of the design.</summary>
    private readonly Control _content = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _title = HudStyle.Outlined(HudStyle.Text(TextSize.Result, HorizontalAlignment.Center), 44);
    private readonly TextureRect _ornament = Picture(TextureRect.StretchModeEnum.KeepAspectCentered);
    private readonly Label _text = HudStyle.Outlined(HudStyle.Text(TextSize.Subheading, HorizontalAlignment.Center), 16);
    private readonly WinnerPodium _podium = new();
    private readonly List<ResultRow> _rows = [];
    private readonly Button _menu = new()
    {
        Text = "matchview.result.menu",
        ThemeTypeVariation = ThemeVariations.PrimaryLargeButton,
        FocusMode = FocusModeEnum.None,
        Scale = Vector2.One * ButtonScale,
    };

    /// <summary>The player goes back to the menu.</summary>
    public event Action? Left;

    public bool? IsWon { get; private set; }
    public string TitleKey => _title.Text;
    public string Text => _text.Text;

    public override void _Ready()
    {
        Visible = false;
        _title.AutoTranslateMode = AutoTranslateModeEnum.Always;
        _text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _rays.Texture = Look.Ui(UiNames.Rays);
        _ornament.Texture = Look.Ui(UiNames.Ornament);
        HudStyle.Sized(_menu, TextSize.LargeButton);

        AddChild(_background);
        _background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_rays);
        AddChild(_content);
        foreach (var part in new Control[] { _title, _ornament, _text, _podium, _menu }) _content.AddChild(part);

        _menu.Pressed += () => Left?.Invoke();
        Resized += Arrange;
        Arrange();
    }

    /// <param name="titleKey">Translation key.</param>
    /// <param name="text">One sentence below the title.</param>
    /// <param name="pawns">Pawns on the podium.</param>
    /// <param name="players">From the top to the bottom.</param>
    public void Open(ResultLook look, string titleKey, string text, IEnumerable<PawnTypeId> pawns, Color pawnColor, IReadOnlyList<ResultPlayer> players)
    {
        IsWon = look == ResultLook.Victory;
        var lost = look == ResultLook.Defeat;
        _background.Texture = Look.Ui(lost ? UiNames.BackgroundMenu : UiNames.BackgroundMatch);
        _rays.Visible = look == ResultLook.Victory;
        _title.Text = titleKey;
        HudStyle.Sized(_title, look == ResultLook.Place ? TextSize.Place : TextSize.Result);
        _title.AddThemeColorOverride("font_color", lost ? Palette.Lavender : UiColors.Amber);
        _ornament.SelfModulate = lost ? Palette.Lavender : Colors.White;
        _text.Text = text;
        _podium.ShowPawns(pawns, pawnColor);
        foreach (var old in _rows) old.QueueFree();
        _rows.Clear();
        foreach (var player in players)
        {
            var row = new ResultRow(player);
            _content.AddChild(row);
            _rows.Add(row);
        }
        Arrange();
        Visible = true;
    }

    /// <summary>The overlay covers the whole screen, and its parent is the area safe for texts and buttons.</summary>
    private void Arrange()
    {
        var safe = GetParent<Control>().Size;
        var scale = Mathf.Min(1, Mathf.Min(safe.X / DesignWidth, safe.Y / Short));
        var tallness = Mathf.Clamp((safe.Y - Short) / (Tall - Short), 0, 1);
        float At(float onTall, float onShort) => Mathf.Lerp(onShort, onTall, tallness);

        _content.Scale = Vector2.One * scale;
        _content.Position = new Vector2((safe.X - DesignWidth * scale) / 2, Mathf.Max(0, safe.Y - Tall) / 2) - new Vector2(OffsetLeft, OffsetTop);

        var top = At(240, 60);
        Place(_title, top - 28, 1040, 220);
        Place(_ornament, top + 244, 680, 34);
        Place(_text, top + 290, 960, 76);
        // More rows need a smaller podium.
        var many = _rows.Count > 2;
        var width = many ? At(840, 560) : At(1000, 860);
        var podium = At(620, 416);
        Place(_podium, podium, width, width / _podium.Ratio);
        var (row, gap) = many ? (136, 18) : (150, 24);
        var rows = many ? At(1370, 890) : At(1530, 1150);
        for (var i = 0; i < _rows.Count; i++) Place(_rows[i], rows + i * (row + gap), 960, row);
        Place(_menu, many ? At(2078, 1540) : At(1964, 1530), 600, 176, ButtonScale);

        var middle = _content.Position + new Vector2(DesignWidth / 2, podium + 340 * width / 1000) * scale;
        _rays.Size = Vector2.One * 2200 * scale;
        _rays.Position = middle - _rays.Size / 2;
    }

    private static void Place(Control part, float top, float width, float height, float scale = 1)
    {
        part.Position = new Vector2((DesignWidth - width) / 2, top);
        part.Size = new Vector2(width, height) / scale;
    }

    private static TextureRect Picture(TextureRect.StretchModeEnum stretch) => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = stretch,
        MouseFilter = MouseFilterEnum.Ignore,
    };
}

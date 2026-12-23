using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The end of a match that somebody has won: the winner's pawns on the podium and how many pawns both players brought home.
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
    private readonly Label _title = HudStyle.Outlined(HudStyle.Text(200, HorizontalAlignment.Center), 44);
    private readonly TextureRect _ornament = Picture(TextureRect.StretchModeEnum.KeepAspectCentered);
    private readonly Label _text = HudStyle.Outlined(HudStyle.Text(56, HorizontalAlignment.Center), 16);
    private readonly WinnerPodium _podium = new();
    private readonly ResultRow _own = new(own: true);
    private readonly ResultRow _enemy = new(own: false);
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

    public override void _Ready()
    {
        Visible = false;
        _title.AutoTranslateMode = AutoTranslateModeEnum.Always;
        _text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _rays.Texture = HudStyle.Ui(UiNames.Rays);
        _ornament.Texture = HudStyle.Ui(UiNames.Ornament);
        HudStyle.Sized(_menu, 95);

        AddChild(_background);
        _background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_rays);
        AddChild(_content);
        foreach (var part in new Control[] { _title, _ornament, _text, _podium, _own, _enemy, _menu }) _content.AddChild(part);

        _menu.Pressed += () => Left?.Invoke();
        Resized += Arrange;
        Arrange();
    }

    /// <param name="text">One sentence below the title.</param>
    /// <param name="pawns">Pawns of the winner.</param>
    public void Open(bool won, string text, IEnumerable<PawnTypeId> pawns, (string Name, int Homes) own, (string Name, int Homes) enemy)
    {
        IsWon = won;
        _background.Texture = HudStyle.Ui(won ? UiNames.BackgroundMatch : UiNames.BackgroundMenu);
        _rays.Visible = won;
        _title.Text = won ? "matchview.result.won" : "matchview.result.lost";
        _title.AddThemeColorOverride("font_color", won ? Palette.Amber : Palette.Lavender);
        _ornament.SelfModulate = won ? Colors.White : Palette.Lavender;
        _text.Text = text;
        _podium.ShowPawns(pawns, own: won);
        _own.ShowPlayer(own.Name, own.Homes);
        _enemy.ShowPlayer(enemy.Name, enemy.Homes);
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
        var width = At(1000, 860);
        var podium = At(620, 416);
        Place(_podium, podium, width, width / _podium.Ratio);
        var rows = At(1530, 1150);
        Place(_own, rows, 960, ResultRow.Height);
        Place(_enemy, rows + ResultRow.Height + 24, 960, ResultRow.Height);
        Place(_menu, At(1964, 1530), 600, 176, ButtonScale);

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

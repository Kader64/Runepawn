using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Ui;

/// <summary>
/// The bar at the top of every screen: the title on the left and, where something is for sale, the balances on the right.
/// It also covers the strip next to the camera, which screens leave free. Put it at the top of a screen, over its content.
/// </summary>
internal sealed partial class ScreenHeader : Control
{
    /// <summary>What the content of a screen leaves free at the top.</summary>
    public const int Height = 136;
    /// <summary>The picture of the bar reaches this much below its line.</summary>
    private const float Edge = 20;
    private const int TitleSize = 96;
    /// <summary>Part of the empty space above the letters that is cut off, so that the title stands well above the gold line.</summary>
    private const int TitleLift = 14;

    private readonly PanelContainer _bar = new() { Name = "Bar", ThemeTypeVariation = ThemeVariations.TopBarPanel };
    private readonly Control _content = new() { Name = "Content", MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(Spacing.ScreenContent, Height) };
    private readonly BalancePlate _crowns = new(Currency.Crowns, new Vector2(352, 24)) { Visible = false };
    private readonly BalancePlate _runes = new(Currency.Runes, new Vector2(704, 24)) { Visible = false };

    /// <summary>Key of the title.</summary>
    [Export] public string Title { get; set; } = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Behind what a scene puts into the header, e.g. a button to go back.
        AddChild(_bar, @internal: InternalMode.Front);
        AddChild(_content, @internal: InternalMode.Front);
        AddTitle();
        _content.AddChild(_crowns);
        _content.AddChild(_runes);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        OffsetBottom = Height;
        GetParent<Control>().ItemRectChanged += Fit;
        Fit();
    }

    public override void _ExitTree() => GetParent<Control>().ItemRectChanged -= Fit;

    /// <param name="wallet"><c>null</c> until the server answers.</param>
    public void Show(Wallet? wallet)
    {
        _crowns.Visible = _runes.Visible = wallet is not null;
        if (wallet is null) return;
        _crowns.Show(wallet.Crowns);
        _runes.Show(wallet.Runes);
    }

    private void AddTitle()
    {
        var title = Look.Line(Title, ThemeVariations.TitleLabel, default, TitleSize, HorizontalAlignment.Left);
        title.Name = "Title";
        _content.AddChild(title);
        var font = new FontVariation { BaseFont = title.GetThemeFont("font") };
        font.SetSpacing(TextServer.SpacingType.Top, -TitleLift);
        title.AddThemeFontOverride("font", font);
    }

    private void Fit()
    {
        var above = Math.Max(0, GlobalPosition.Y);
        (_bar.Position, _bar.Size) = (new Vector2(0, -above), new Vector2(Size.X, above + Height + Edge));
        _content.Position = new Vector2((Size.X - Spacing.ScreenContent) / 2, 0);
    }
}

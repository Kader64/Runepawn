using System.Globalization;
using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Menu;

/// <summary>How much of a currency the player has. Empty until the server answers.</summary>
internal sealed partial class BalancePlate : Panel
{
    private static readonly NumberFormatInfo Numbers = new() { NumberGroupSeparator = "\u00a0" };

    private readonly Label _number = new()
    {
        ThemeTypeVariation = ThemeVariations.BalanceLabel,
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
        VerticalAlignment = VerticalAlignment.Center,
        MouseFilter = MouseFilterEnum.Ignore,
    };
    private readonly TextureRect _icon = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    [Export] public Currency Currency { get; set; }

    public string Text => _number.Text;

    public override void _Ready()
    {
        var isCrowns = Currency == Currency.Crowns;
        MouseFilter = MouseFilterEnum.Ignore;
        ThemeTypeVariation = isCrowns ? ThemeVariations.CrownsPanel : ThemeVariations.RunesPanel;
        _icon.Texture = GD.Load<Texture2D>(AssetFolders.Ui + (isCrowns ? UiNames.IconCrowns : UiNames.IconRunes));
        AddChild(_icon);
        AddChild(_number);
        Resized += Arrange;
        Arrange();
    }

    public void Show(int amount) => _number.Text = amount.ToString("N0", Numbers);

    private void Arrange()
    {
        const float edge = 12;
        var icon = Size.Y - edge * 2;
        (_icon.Position, _icon.Size) = (new Vector2(edge, edge), new Vector2(icon, icon));
        // The line of the text is higher than a low plate, so it is centered by hand.
        _number.Size = new Vector2(Size.X - icon - 44, 0);
        _number.Position = new Vector2(icon + 28, (Size.Y - _number.Size.Y) / 2);
    }
}

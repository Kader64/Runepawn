using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Ui;

/// <summary>How much of a currency the player has. Empty until the server answers.</summary>
internal sealed partial class BalancePlate : Panel
{
    public static readonly Vector2 PlateSize = new(328, 88);

    private const float ReceiveScale = 1.25f;
    private const float ReceiveSeconds = 0.15f;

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
    private Tween? _jump;

    // Godot needs a constructor without parameters.
    public BalancePlate()
    {
    }

    public BalancePlate(Currency currency, Vector2 position) =>
        (Name, Currency, Position, Size) = (currency.ToString(), currency, position, PlateSize);

    [Export] public Currency Currency { get; set; }

    public string Text => _number.Text;

    /// <summary>The icon on the screen, for what flies to it.</summary>
    public Rect2 IconArea => GetGlobalTransform() * new Rect2(_icon.Position, _icon.Size);

    public override void _Ready()
    {
        var isCrowns = Currency == Currency.Crowns;
        MouseFilter = MouseFilterEnum.Ignore;
        ThemeTypeVariation = isCrowns ? ThemeVariations.CrownsPanel : ThemeVariations.RunesPanel;
        _icon.Texture = Look.Icon(Currency);
        AddChild(_icon);
        AddChild(_number);
        Resized += Arrange;
        Arrange();
    }

    public void Show(int amount) => _number.Text = Look.Number(amount);

    /// <summary>As <see cref="Show"/>, and the icon jumps, because something has just landed in it.</summary>
    public void Receive(int amount)
    {
        Show(amount);
        _jump?.Kill();
        _icon.PivotOffset = _icon.Size / 2;
        _icon.Scale = Vector2.One * ReceiveScale;
        _jump = CreateTween();
        _jump.TweenProperty(_icon, "scale", Vector2.One, ReceiveSeconds);
    }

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

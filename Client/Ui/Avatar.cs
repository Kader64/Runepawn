using System.Globalization;
using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>The first letter of a player's name, or a robot for a bot, in a gold frame that keeps its shape in every size.</summary>
internal sealed partial class Avatar : Control
{
    /// <summary>The frame is drawn for this size.</summary>
    private const float Drawn = 132;

    private readonly PanelContainer _frame = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _letter = Look.Plain("", ThemeVariations.SubheadingLabel, default, align: HorizontalAlignment.Center);
    private readonly TextureRect _robot = Look.Picture(Look.Ui(UiNames.IconBot), default);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Next to the frame and not in it, because the frame is enlarged.
        foreach (var part in new Control[] { _frame, _letter, _robot }) AddChild(part);
        Resized += Arrange;
        Arrange();
    }

    /// <param name="frame">One of the avatar panels in <see cref="ThemeVariations"/>.</param>
    public void Show(string name, bool isBot = false, string frame = ThemeVariations.AvatarPanel)
    {
        _frame.ThemeTypeVariation = frame;
        _letter.Text = name.Length == 0 ? "" : StringInfo.GetNextTextElement(name).ToUpperInvariant();
        (_letter.Visible, _robot.Visible) = (!isBot, isBot);
    }

    private void Arrange()
    {
        var side = Size.Y;
        (_frame.Scale, _frame.Size) = (Vector2.One * side / Drawn, Vector2.One * Drawn);
        _letter.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(side * 0.55f));
        var outline = Mathf.RoundToInt(side * 0.12f);
        _letter.AddThemeConstantOverride("outline_size", outline);
        _letter.AddThemeConstantOverride("shadow_outline_size", outline);
        // The lower edge of the frame is thicker, so the middle of its face is a little higher.
        (_letter.Position, _letter.Size) = (new Vector2(0, -side * 0.025f), Vector2.One * side);
        (_robot.Position, _robot.Size) = (new Vector2(0.2f, 0.17f) * side, Vector2.One * side * 0.6f);
    }
}

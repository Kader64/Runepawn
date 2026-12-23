using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The first letter of a player's name, or a robot for a bot, in a gold frame that keeps its shape in every size.</summary>
internal sealed partial class Avatar : Control
{
    /// <summary>The frame is drawn for this size.</summary>
    private const float Drawn = 132;

    private readonly PanelContainer _frame = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _letter = HudStyle.Outlined(HudStyle.Text(80, HorizontalAlignment.Center), 18);
    private readonly TextureRect _robot = HudStyle.Picture(HudStyle.Ui(UiNames.IconBot));

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Next to the frame and not in it, because the frame is enlarged.
        foreach (var part in new Control[] { _frame, _letter, _robot }) AddChild(part);
        Resized += Arrange;
        Arrange();
    }

    public void ShowPlayer(SeatInfo player)
    {
        _frame.ThemeTypeVariation = player.Style.Avatar;
        _letter.Text = HudStyle.FirstLetter(player.Name);
        (_letter.Visible, _robot.Visible) = (!player.IsBot, player.IsBot);
    }

    private void Arrange()
    {
        var side = Size.Y;
        (_frame.Scale, _frame.Size) = (Vector2.One * side / Drawn, Vector2.One * Drawn);
        HudStyle.Sized(_letter, Mathf.RoundToInt(side * 0.55f));
        var outline = Mathf.RoundToInt(side * 0.12f);
        _letter.AddThemeConstantOverride("outline_size", outline);
        _letter.AddThemeConstantOverride("shadow_outline_size", outline);
        // The lower edge of the frame is thicker, so the middle of its face is a little higher.
        (_letter.Position, _letter.Size) = (new Vector2(0, -side * 0.025f), Vector2.One * side);
        (_robot.Position, _robot.Size) = (new Vector2(0.2f, 0.17f) * side, Vector2.One * side * 0.6f);
    }
}

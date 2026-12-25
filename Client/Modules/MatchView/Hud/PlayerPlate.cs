using Godot;
using Runepawn.Client.Ui;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>A plate of one player before the match: the avatar from edge to edge, the name and who it is.</summary>
/// <param name="large">For two players. Four get lower plates.</param>
/// <param name="mirrored">The avatar stands on the right.</param>
internal sealed partial class PlayerPlate(SeatInfo player, bool large, bool mirrored) : Control
{
    public const int Width = 960;
    /// <summary>From the avatar to the name, and from the name to the edge.</summary>
    private const int Gap = Spacing.Parts;

    /// <summary>The frame is drawn for a lower plate, so on a large one it is enlarged together with its corners.</summary>
    private readonly float _panelScale = large ? 1.4f : 1;

    private readonly PanelContainer _panel = new() { ThemeTypeVariation = player.Style.Panel, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Avatar _avatar = new();
    private readonly VBoxContainer _texts = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, large ? 0 : -6);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var side = mirrored ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        var name = HudStyle.Outlined(HudStyle.Text(large ? TextSize.Heading : TextSize.Subheading, side), large ? 22 : 16);
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsisForce;
        name.Text = player.Name;
        var role = HudStyle.Text(large ? TextSize.Text : TextSize.Note, side);
        role.AutoTranslateMode = AutoTranslateModeEnum.Always;
        role.Text = player.Style.IsOwn ? "matchview.intro.you" : "matchview.intro.opponent";
        _texts.AddChild(name);
        _texts.AddChild(role);
        AddChild(_panel);
        AddChild(_avatar);
        _avatar.Show(player.Name, player.IsBot, player.Style.Avatar);
        AddChild(_texts);
        Resized += Arrange;
        Arrange();
    }

    private void Arrange()
    {
        var side = Size.Y;
        (_panel.Scale, _panel.Size) = (Vector2.One * _panelScale, Size / _panelScale);
        (_avatar.Position, _avatar.Size) = (new Vector2(mirrored ? Size.X - side : 0, 0), Vector2.One * side);
        _texts.Position = new Vector2(mirrored ? Gap : side + Gap, -6);
        _texts.Size = new Vector2(Size.X - side - 2 * Gap, side);
    }
}

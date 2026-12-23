using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>A large plate of one player before the match: the first letter from edge to edge, the name and who it is.</summary>
internal sealed partial class PlayerPlate(bool own) : Control
{
    public const int Width = 960;

    /// <summary>The frames are drawn for a lower plate, so they are enlarged together with their corners.</summary>
    private const float PanelScale = 1.4f, AvatarScale = 1.85f;
    private const int Gap = 36;

    private readonly PanelContainer _panel = new() { ThemeTypeVariation = own ? ThemeVariations.OwnPanel : ThemeVariations.EnemyPanel, MouseFilter = MouseFilterEnum.Ignore };
    private readonly PanelContainer _avatar = new() { ThemeTypeVariation = own ? ThemeVariations.AvatarPanel : ThemeVariations.EnemyAvatarPanel, MouseFilter = MouseFilterEnum.Ignore };
    private readonly VBoxContainer _texts = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 0);
    private readonly Label _letter = HudStyle.Outlined(HudStyle.Text(134, HorizontalAlignment.Center), 28);
    private readonly Label _name = HudStyle.Outlined(HudStyle.Text(72, own ? HorizontalAlignment.Left : HorizontalAlignment.Right), 22);
    private readonly Label _role = HudStyle.Text(46, own ? HorizontalAlignment.Left : HorizontalAlignment.Right);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _role.AutoTranslateMode = AutoTranslateModeEnum.Always;
        _role.Text = own ? "matchview.intro.you" : "matchview.intro.opponent";
        _texts.AddChild(_name);
        _texts.AddChild(_role);
        AddChild(_panel);
        AddChild(_avatar);
        // Over the avatar and not in it, because the avatar is enlarged.
        AddChild(_letter);
        AddChild(_texts);
        Resized += Arrange;
        Arrange();
    }

    public void ShowName(string name)
    {
        _letter.Text = HudStyle.FirstLetter(name);
        _name.Text = name;
    }

    private void Arrange()
    {
        var side = Size.Y;
        var avatarLeft = own ? 0 : Size.X - side;
        (_panel.Scale, _panel.Size) = (Vector2.One * PanelScale, Size / PanelScale);
        (_avatar.Scale, _avatar.Size) = (Vector2.One * AvatarScale, Vector2.One * side / AvatarScale);
        _avatar.Position = new Vector2(avatarLeft, 0);
        // The lower edge of the frame is thicker, so the middle of its face is a little higher.
        (_letter.Position, _letter.Size) = (new Vector2(avatarLeft, -6), Vector2.One * side);
        _texts.Position = new Vector2(own ? side + Gap : Gap, -6);
        _texts.Size = new Vector2(Size.X - side - 2 * Gap, side);
    }
}

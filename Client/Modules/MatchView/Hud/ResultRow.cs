using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>One player on the result screen: the first letter from edge to edge, the name and the pawns in home.</summary>
internal sealed partial class ResultRow(bool own) : Control
{
    public const int Height = 150;

    private readonly Label _letter = HudStyle.Outlined(HudStyle.Text(80, HorizontalAlignment.Center), 18);
    private readonly Label _name = HudStyle.Outlined(HudStyle.Text(54), 16);
    private readonly HomeRow _homes = new() { Alignment = BoxContainer.AlignmentMode.End };

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var panel = new PanelContainer { ThemeTypeVariation = own ? ThemeVariations.OwnPanel : ThemeVariations.EnemyPanel };
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var row = HudStyle.Spaced(new HBoxContainer(), 16);
        panel.AddChild(row);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(Height - 16, 0), MouseFilter = MouseFilterEnum.Ignore });
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(_name);
        row.AddChild(_homes);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0), MouseFilter = MouseFilterEnum.Ignore });

        var avatar = new PanelContainer
        {
            ThemeTypeVariation = own ? ThemeVariations.AvatarPanel : ThemeVariations.EnemyAvatarPanel,
            Size = new Vector2(Height, Height),
        };
        avatar.AddChild(_letter);
        AddChild(avatar);
    }

    public void ShowPlayer(string name, int homes)
    {
        _letter.Text = HudStyle.FirstLetter(name);
        _name.Text = name;
        _homes.Show(homes);
    }
}

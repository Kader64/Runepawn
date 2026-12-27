using Godot;
using Runepawn.Client.Ui;

namespace Runepawn.Client.MatchView.Hud;

/// <param name="Homes">Pawns in home.</param>
/// <param name="Place"><c>null</c> in a match of two, where the title says it all.</param>
/// <param name="Note">Below the name, <c>null</c> when there is nothing to explain.</param>
internal sealed record ResultPlayer(SeatInfo Info, int Homes, int? Place, string? Note = null);

/// <summary>One player on the result screen: the avatar from edge to edge, the place, the name and the pawns in home.</summary>
internal sealed partial class ResultRow(ResultPlayer player) : Control
{
    private readonly Avatar _avatar = new();
    private readonly Control _avatarSpace = new() { MouseFilter = MouseFilterEnum.Ignore };

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var panel = new PanelContainer { ThemeTypeVariation = player.Info.Style.Panel };
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var row = HudStyle.Spaced(new HBoxContainer(), Spacing.Label);
        panel.AddChild(row);
        row.AddChild(_avatarSpace);
        if (player.Place is { } place)
        {
            var number = HudStyle.Outlined(HudStyle.Text(TextSize.Subheading, HorizontalAlignment.Center), 16);
            number.Text = $"{place}";
            number.CustomMinimumSize = new Vector2(48, 0);
            row.AddChild(number);
        }
        var name = HudStyle.Outlined(HudStyle.Text(TextSize.Subheading), 16);
        name.Text = player.Info.Name;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsisForce;
        // The lines have empty space above and below the letters. Closer together, both fit in the row without making it higher.
        var texts = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill }, -Spacing.Parts);
        texts.AddChild(name);
        if (player.Note is { } words)
        {
            var note = HudStyle.Outlined(HudStyle.Text(TextSize.Note), 14);
            note.Text = words;
            texts.AddChild(note);
        }
        row.AddChild(texts);
        var homes = new HomeRow { Alignment = BoxContainer.AlignmentMode.End, HomeIcon = player.Info.Style.HomeIcon };
        row.AddChild(homes);
        homes.Show(player.Homes);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0), MouseFilter = MouseFilterEnum.Ignore });

        AddChild(_avatar);
        _avatar.Show(player.Info.Name, player.Info.IsBot, player.Info.Style.Avatar);
        Resized += Arrange;
        Arrange();
    }

    private void Arrange()
    {
        _avatar.Size = Vector2.One * Size.Y;
        _avatarSpace.CustomMinimumSize = new Vector2(Size.Y - 16, 0);
    }
}

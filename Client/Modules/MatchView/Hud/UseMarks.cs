using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>How often an ability can be used: gems for the uses, turns until it is ready again, or the sign of one that works on its own.</summary>
internal sealed partial class UseMarks : HBoxContainer
{
    /// <summary>More gems than this do not fit on a card, so a number is shown.</summary>
    private const int MostGems = 4;

    private readonly int _size;
    private readonly Label _number;
    private readonly List<TextureRect> _icons = [];

    public UseMarks(int size)
    {
        _size = size;
        _number = HudStyle.Outlined(HudStyle.Text(size), 12);
        Alignment = AlignmentMode.Center;
        HudStyle.Spaced(this, Spacing.Small);
        // The digits of the font hang below the middle of the icons.
        _number.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginBottom = size * 0.25f });
        AddChild(_number);
    }

    /// <param name="left"><c>null</c> means unlimited.</param>
    /// <param name="limit">All uses, when known.</param>
    /// <param name="worksInHome">The sign without any limit is the one of <see cref="AbilityKind.Home"/>.</param>
    public void Show(int? left, int? limit, bool hasCooldown, int cooldownLeft, bool worksInHome = false)
    {
        var icons = new List<string>();
        var number = "";
        if (cooldownLeft > 0) (number, icons) = (cooldownLeft.ToString(), [UiNames.IconCooldown]);
        else if (left is { } uses)
        {
            var all = Math.Max(uses, limit ?? uses);
            if (all > MostGems) (number, icons) = (uses.ToString(), [UiNames.IconUseLeft]);
            else icons = [.. Enumerable.Range(0, all).Select(i => i < uses ? UiNames.IconUseLeft : UiNames.IconUseSpent)];
        }
        else icons = [hasCooldown ? UiNames.IconCooldown : worksInHome ? UiNames.IconInHome : UiNames.IconPassive];

        while (_icons.Count < icons.Count)
        {
            var icon = Look.Symbol(null, new Vector2(_size, _size));
            _icons.Add(icon);
            AddChild(icon);
            // The number stays behind the icons.
            MoveChild(icon, _icons.Count - 1);
        }
        for (var i = 0; i < _icons.Count; i++)
        {
            _icons[i].Visible = i < icons.Count;
            if (i < icons.Count) _icons[i].Texture = Look.Ui(icons[i]);
        }
        _number.Text = number;
        _number.Visible = number != "";
    }
}

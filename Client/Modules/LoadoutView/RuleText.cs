using System.Text.RegularExpressions;
using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// Shows a description in the scheme from <c>Shared/Balance/README.md</c>: the first line says what the ability does, lines with
/// <c>-</c> are its rules, and lines with <c>&gt;</c> explain a keyword. Keywords stand between <c>**</c>. Numbers are bold too.
/// </summary>
internal sealed partial class RuleText : VBoxContainer
{
    private const int EffectSize = 48;
    private const int RuleSize = 42;
    private const int NoteSize = 38;
    private const int MarkSize = 26;
    private const int FirstLineHeight = 50;
    private const int MarkDrop = 12;

    private static readonly Color Keyword = new("ffd070");
    private static readonly Color Number = new("fff6e3");
    private static readonly Color Rule = new("f1e9fb");
    private static readonly Color Note = new("d9cdf0");

    public RuleText()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 16);
    }

    /// <param name="detailed"><c>false</c> shows only what the ability does.</param>
    public void Show(string description, bool detailed)
    {
        Look.Clear(this);
        foreach (var line in description.Split('\n').Take(detailed ? int.MaxValue : 1))
        {
            if (line.StartsWith("- ")) AddChild(WithMark(Text(line[2..], RuleSize, Rule)));
            else if (line.StartsWith("> "))
            {
                AddChild(new ColorRect { Color = new Color("c9b0f2") { A = 0.35f }, CustomMinimumSize = new Vector2(0, 4), MouseFilter = MouseFilterEnum.Ignore });
                AddChild(Text(line[2..], NoteSize, Note));
            }
            else AddChild(Text(line, EffectSize, Number));
        }
    }

    private static HBoxContainer WithMark(RichTextLabel text)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 18);
        var mark = Look.Picture(Look.Ui(UiNames.IconUseLeft), default);
        // Level with the small letters of the first line.
        var place = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        place.AddThemeConstantOverride("margin_top", MarkDrop);
        mark.CustomMinimumSize = new Vector2(MarkSize, FirstLineHeight);
        place.AddChild(mark);
        row.AddChild(place);
        row.AddChild(text);
        return row;
    }

    private static RichTextLabel Text(string text, int size, Color color)
    {
        var label = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        label.AddThemeFontSizeOverride("normal_font_size", size);
        label.AddThemeFontSizeOverride("bold_font_size", size);
        label.AddThemeConstantOverride("line_separation", -6);
        label.AddThemeColorOverride("default_color", color);
        label.Text = Highlight(text);
        return label;
    }

    private static string Highlight(string text)
    {
        var parts = text.Split("**");
        for (var i = 0; i < parts.Length; i++)
        {
            parts[i] = i % 2 == 1
                ? $"[b][color=#{Keyword.ToHtml(false)}]{parts[i]}[/color][/b]"
                : Numbers().Replace(parts[i], $"[b][color=#{Number.ToHtml(false)}]$0[/color][/b]");
        }
        return string.Concat(parts);
    }

    [GeneratedRegex(@"\+?\d+")]
    private static partial Regex Numbers();
}

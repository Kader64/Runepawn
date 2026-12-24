using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Runepawn.Client.Tests.App;

/// <summary>
/// Finds text sizes, colors and gaps that a screen or a shared part sets by hand instead of taking them from <c>Client/Ui</c>, as <c>Docs/ui-style.md</c> asks.
/// It reads the files as text, without starting Godot.
/// </summary>
public sealed partial class UiStyleTests
{
    private static readonly string Client = FindClient();

    /// <summary>Colors of the 3D scenes, the board and the effects, which are no part of the interface, and the shared list itself.</summary>
    private static readonly string[] OwnColors =
        ["Ui/UiColors.cs", "Modules/MatchView/Stage/", "Modules/Menu/Controls/PawnShowcase.cs", "Modules/Menu/Controls/RuneRing.cs"];

    [Fact]
    public void Scenes_and_the_theme_use_only_the_text_sizes_of_the_list()
    {
        var sizes = Number().Matches(Read("Ui/TextSize.cs")).Select(match => match.Groups[1].Value).ToHashSet();
        var files = Files("Modules", "*.tscn").Append("App/Theme/runepawn_theme.tres");

        Assert.NotEmpty(sizes);
        Assert.Empty(files.SelectMany(file => SceneTextSize().Matches(Read(file))
            .Where(match => !sizes.Contains(match.Groups[1].Value)).Select(match => $"{file}: {match.Value}")));
    }

    [Fact]
    public void Code_takes_text_sizes_from_the_list() =>
        Assert.Empty(CodeFiles().SelectMany(file => File.ReadLines(Path.Combine(Client, file))
            .Where(line => CodeTextSize().IsMatch(Place().Replace(line, ""))).Select(line => $"{file}: {line.Trim()}")));

    [Fact]
    public void Screens_and_shared_parts_take_colors_from_the_shared_list()
    {
        var shared = SharedColor().Matches(Read("Ui/UiColors.cs")).Select(match => match.Groups[1].Value).ToHashSet();

        Assert.Empty(Count(file => file.EndsWith(".cs", StringComparison.Ordinal)
            ? OwnColors.Any(file.StartsWith) ? 0 : CodeColor().Count(Read(file))
            : SceneColor().Matches(Read(file)).Count(match => !shared.Contains(Hex(match)))));
    }

    /// <summary>In code a gap has a name from <c>Spacing</c>. A scene cannot use the names, so there it is a multiple of 8.</summary>
    [Fact]
    public void Screens_and_shared_parts_take_gaps_from_the_shared_list() =>
        Assert.Empty(Count(file => file.EndsWith(".cs", StringComparison.Ordinal)
            ? CodeGap().Count(Read(file))
            : SceneGap().Matches(Read(file)).Count(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) % 8 != 0)));

    private static IEnumerable<string> Count(Func<string, int> count) => CodeFiles().Concat(Files("Modules", "*.tscn"))
        .Select(file => (File: file, Count: count(file))).Where(found => found.Count > 0).Select(found => $"{found.File}: {found.Count}");

    private static IEnumerable<string> CodeFiles() => Files("Modules", "*.cs").Concat(Files("Ui", "*.cs"));

    private static string Hex(Match color) => string.Concat(Enumerable.Range(1, 3)
        .Select(part => (int)Math.Round(double.Parse(color.Groups[part].Value, CultureInfo.InvariantCulture) * 255)).Select(value => value.ToString("x2")));

    private static IEnumerable<string> Files(string folder, string pattern) =>
        Directory.GetFiles(Path.Combine(Client, folder), pattern, SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Client, file).Replace('\\', '/'))
            .Where(file => !file.Contains("/obj/", StringComparison.Ordinal) && !file.Contains("/bin/", StringComparison.Ordinal));

    private static string Read(string file) => File.ReadAllText(Path.Combine(Client, file));

    private static string FindClient([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "../../../Client"));

    [GeneratedRegex(@"= (\d+)[,;]")]
    private static partial Regex Number();

    [GeneratedRegex(@"font_sizes/font_size = (\d+)")]
    private static partial Regex SceneTextSize();

    /// <summary>Positions and sizes of parts, which stand between the arguments of a label.</summary>
    [GeneratedRegex(@"new (?:Rect2|Vector2)\((?:[^()]|\([^()]*\))*\)")]
    private static partial Regex Place();

    [GeneratedRegex(@"HudStyle\.Text\(\d|(?:Sized|Look\.Fit)\([^,]+, \d|font_size"", \d|fontSize: \d|(?:Look\.(?:Line|Plain)|AddText)\(.*, \d{2}")]
    private static partial Regex CodeTextSize();

    [GeneratedRegex(@"new\(""([0-9a-f]{6})""\)")]
    private static partial Regex SharedColor();

    [GeneratedRegex(@"(?:new|Color)\(""[0-9a-fA-F]{6,8}""|new Color\([0-9]")]
    private static partial Regex CodeColor();

    /// <summary>Not white, which only changes how much a part is seen.</summary>
    [GeneratedRegex(@"olor = Color\((?!1, 1, 1,)([\d.]+), ([\d.]+), ([\d.]+),")]
    private static partial Regex SceneColor();

    [GeneratedRegex(@"(?:ConstantOverride\(""(?:(?:[hv]_)?separation|margin_\w+)"", |HudStyle\.Spaced\(.*, )-?[1-9]\d*\)")]
    private static partial Regex CodeGap();

    [GeneratedRegex(@"theme_override_constants/(?:(?:[hv]_)?separation|margin_\w+) = (-?\d+)")]
    private static partial Regex SceneGap();
}

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Runepawn.Contracts.Assets;
using Xunit;

namespace Runepawn.Client.Tests.App;

/// <summary>Compares the interface graphics and the theme with the names in the contracts, without starting Godot.</summary>
public sealed partial class UiFilesTests
{
    private static readonly string Theme = File.ReadAllText(PathOf("res://App/Theme/runepawn_theme.tres"));

    [Fact]
    public void Every_named_graphic_exists() =>
        Assert.All(Constants(typeof(UiNames)), name => Assert.True(File.Exists(PathOf(AssetFolders.Ui + name)), name));

    [Fact]
    public void Every_graphic_is_named_or_used_by_the_theme()
    {
        var names = Constants(typeof(UiNames)).ToHashSet();
        var files = Directory.GetFiles(PathOf(AssetFolders.Ui)).Select(file => Path.GetFileName(file)!).Where(file => !file.EndsWith(".import"));

        Assert.All(files, file => Assert.True(names.Contains(file) || Theme.Contains($"\"{AssetFolders.Ui}{file}\""), file));
    }

    [Fact]
    public void Theme_variations_match_the_contracts() =>
        Assert.Equal(Constants(typeof(ThemeVariations)).Order(StringComparer.Ordinal),
            Variation().Matches(Theme).Select(match => match.Groups[1].Value).Order(StringComparer.Ordinal));

    /// <summary>The names are written out in the theme, the scenes and the code. Names made from an id, e.g. of an effect, count too.</summary>
    [Fact]
    public void Every_graphic_and_theme_variation_is_used()
    {
        var used = string.Join('\n', new[] { "Modules", "Ui", "App" }
            .SelectMany(folder => Directory.GetFiles(PathOf("res://" + folder), "*.*", SearchOption.AllDirectories))
            .Where(file => file.EndsWith(".cs") || file.EndsWith(".tscn")).Select(File.ReadAllText));

        Assert.All(typeof(UiNames).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => !field.Name.StartsWith("Effect")),
            field => Assert.True(used.Contains($"UiNames.{field.Name}") || used.Contains($"/{field.GetRawConstantValue()}\""), field.Name));
        Assert.All(Constants(typeof(ThemeVariations)),
            name => Assert.True(Regex.IsMatch(used, $@"ThemeVariations\.{name}\b") || used.Contains($"\"{name}\""), name));
    }

    [Fact]
    public void Import_settings_are_committed()
    {
        var files = Directory.GetFiles(PathOf(AssetFolders.Ui)).Where(file => !file.EndsWith(".import"));

        Assert.All(files, file => Assert.True(File.Exists(file + ".import"), $"Import the project in Godot and commit {file}.import"));
    }

    private static IEnumerable<string> Constants(Type names) =>
        names.GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!);

    private static string PathOf(string path, [CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile)!, "../../../Client", path["res://".Length..]);

    [GeneratedRegex(@"^(\w+)/base_type", RegexOptions.Multiline)]
    private static partial Regex Variation();
}

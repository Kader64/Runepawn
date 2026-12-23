using System.Text.RegularExpressions;
using Runepawn.Client.App;
using Runepawn.Contracts.Common;
using Xunit;

namespace Runepawn.Client.Tests.App;

/// <summary>Checks the translation files of App and of every module.</summary>
public sealed partial class TranslationTests
{
    private static readonly string Client = Path.Combine(FindRoot(), "Client");

    [GeneratedRegex(@"\{\d+")]
    private static partial Regex Placeholder();

    [Fact]
    public void Both_languages_have_the_same_keys_and_placeholders()
    {
        foreach (var folder in Folders())
        {
            var (polish, english) = (Read(folder, "pl"), Read(folder, "en"));

            Assert.Equal(polish.Keys.Order(), english.Keys.Order());
            foreach (var (key, text) in polish)
            {
                Assert.False(string.IsNullOrWhiteSpace(text), key);
                Assert.False(string.IsNullOrWhiteSpace(english[key]), key);
                Assert.Equal(Placeholders(text), Placeholders(english[key]));
            }
        }
    }

    [Fact]
    public void Key_belongs_to_one_module()
    {
        var keys = Folders().SelectMany(folder => Read(folder, "en").Keys);

        Assert.Empty(keys.GroupBy(key => key).Where(group => group.Count() > 1).Select(group => group.Key));
    }

    [Fact]
    public void Every_error_code_has_a_text()
    {
        var texts = Read(Path.Combine(Client, "App", "Translations"), "en");

        Assert.All(Enum.GetNames<ErrorCode>(), code => Assert.Contains("error." + code, texts.Keys));
    }

    [Fact]
    public void Repeated_key_is_rejected() =>
        Assert.Throws<FormatException>(() => TranslationFile.Parse("""{ "a": "1", "a": "2" }"""));

    private static IEnumerable<string> Placeholders(string text) =>
        Placeholder().Matches(text).Select(match => match.Value).Distinct().Order();

    private static IEnumerable<string> Folders() =>
        Directory.GetFiles(Client, "pl.json", SearchOption.AllDirectories).Select(file => Path.GetDirectoryName(file)!);

    private static IReadOnlyDictionary<string, string> Read(string folder, string language) =>
        TranslationFile.Parse(File.ReadAllText(Path.Combine(folder, language + ".json")));

    private static string FindRoot()
    {
        var directory = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(directory, "Runepawn.slnx")))
            directory = Path.GetDirectoryName(directory) ?? throw new DirectoryNotFoundException("Runepawn.slnx");
        return directory;
    }
}

using System.Runtime.CompilerServices;
using System.Text.Json;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Xunit;

namespace Runepawn.Client.Tests.App;

/// <summary>Every character and set of the game has the layers of its card.</summary>
public sealed class CardFilesTests
{
    [Fact]
    public void Card_files_match_the_characters_and_sets()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(PathOf("../../../Shared/Balance/characters.json")));
        IEnumerable<string> Ids(string list) => document.RootElement.GetProperty(list).EnumerateArray().Select(item => item.GetProperty("id").GetString()!);

        string[] expected =
        [
            CardNames.Badge, CardNames.CommanderBackground, CardNames.CommanderFrame, CardNames.CommanderFrameChosen,
            .. Ids("pawns").Select(id => CardNames.Figure(new PawnTypeId(id))),
            .. Ids("commanders").Select(id => CardNames.Figure(new CommanderId(id))),
            .. Ids("sets").Select(id => new PawnSetId(id)).SelectMany(set => new[] { CardNames.Background(set), CardNames.Frame(set), CardNames.Frame(set, chosen: true) }),
        ];
        var folder = PathOf("../../../Client/" + AssetFolders.Cards["res://".Length..]);
        var files = Directory.GetFiles(folder).Select(file => Path.GetFileName(file)!).ToList();

        Assert.Equal(expected.Order(StringComparer.Ordinal), files.Where(file => !file.EndsWith(".import")).Order(StringComparer.Ordinal));
        Assert.All(expected, file => Assert.Contains(file + ".import", files));
    }

    private static string PathOf(string path, [CallerFilePath] string thisFile = "") => Path.Combine(Path.GetDirectoryName(thisFile)!, path);
}

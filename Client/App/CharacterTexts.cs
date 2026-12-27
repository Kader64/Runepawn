using System.Text.Json;

namespace Runepawn.Client.App;

/// <summary>
/// Names and descriptions of pawns, abilities, commanders and sets from <c>Shared/Balance/characters.json</c>, under the keys that the
/// server's catalog uses. A description may name a value of its
/// character, e.g. <c>{poisonTurns}</c>, or one that all characters share, e.g. <c>{speedSteps}</c>.
/// </summary>
internal static class CharacterTexts
{
    public static IReadOnlyDictionary<string, string> Load(string locale)
    {
        using var stream = typeof(CharacterTexts).Assembly.GetManifestResourceStream("characters.json")!;
        using var reader = new System.IO.StreamReader(stream);
        return Parse(reader.ReadToEnd(), locale);
    }

    public static IReadOnlyDictionary<string, string> Parse(string json, string locale)
    {
        using var document = JsonDocument.Parse(json);
        var texts = new Dictionary<string, string>();

        foreach (var pawn in document.RootElement.GetProperty("pawns").EnumerateArray())
        {
            Add("pawn", pawn, "name");
            var ability = pawn.GetProperty("ability");
            Add("ability", ability, "name");
            Add("ability", ability, "description");
        }

        foreach (var commander in document.RootElement.GetProperty("commanders").EnumerateArray())
        {
            Add("commander", commander, "name");
            Add("commander", commander, "description");
        }

        if (document.RootElement.TryGetProperty("sets", out var sets))
            foreach (var set in sets.EnumerateArray())
            {
                Add("set", set, "name");
                if (!set.TryGetProperty("coming", out var coming)) continue;
                foreach (var pawn in coming.EnumerateArray()) Add("pawn", pawn, "name");
            }

        return texts;

        void Add(string group, JsonElement item, string field) => texts.Add(
            $"{group}.{item.GetProperty("id").GetString()}.{field}",
            FillIn(item.GetProperty(field).GetProperty(locale).GetString()!, item));

        string FillIn(string text, JsonElement item)
        {
            IEnumerable<JsonProperty> values = item.EnumerateObject().Where(property => property.Value.ValueKind == JsonValueKind.Number);
            if (item.TryGetProperty("values", out var own)) values = values.Concat(own.EnumerateObject());
            if (document.RootElement.TryGetProperty("effects", out var shared)) values = values.Concat(shared.EnumerateObject());
            foreach (var value in values)
                text = text.Replace($"{{{value.Name}}}", value.Value.ValueKind == JsonValueKind.String
                    ? document.RootElement.GetProperty("words").GetProperty(value.Value.GetString()!).GetProperty(locale).GetString()
                    : value.Value.GetRawText());
            return text;
        }
    }
}

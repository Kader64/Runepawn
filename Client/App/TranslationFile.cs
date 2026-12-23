using System.Text.Json;

namespace Runepawn.Client.App;

/// <summary>A flat JSON object with translation keys and texts.</summary>
internal static class TranslationFile
{
    public static IReadOnlyDictionary<string, string> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var texts = new Dictionary<string, string>();
        foreach (var property in document.RootElement.EnumerateObject())
            if (!texts.TryAdd(property.Name, property.Value.GetString() ?? ""))
                throw new FormatException($"Translation key {property.Name} appears twice.");
        return texts;
    }
}

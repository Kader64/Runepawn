namespace Runepawn.Client.Ui;

/// <summary>Chooses the text for a number, because Polish has three forms: 1 tura, 3 tury, 5 tur. English repeats the last one.</summary>
internal static class Plurals
{
    /// <returns>The key with <c>_one</c>, <c>_few</c> or <c>_many</c> at the end.</returns>
    public static string Key(string key, int count) => key + (count == 1 ? "_one"
        : count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14 ? "_few"
        : "_many");
}

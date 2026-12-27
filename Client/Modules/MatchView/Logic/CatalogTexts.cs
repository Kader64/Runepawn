using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// Text keys of pawns, abilities and commanders for the moments when the catalog is not loaded.
/// They follow the catalog's scheme. App loads the texts from <c>Shared/Balance/characters.json</c>.
/// </summary>
internal static class CatalogTexts
{
    public static string PawnName(PawnTypeId pawn) => $"pawn.{pawn}.name";
    public static string AbilityName(AbilityId ability) => $"ability.{ability}.name";
    public static string CommanderName(CommanderId commander) => $"commander.{commander}.name";

    /// <summary>Readable text when a key has no translation: <c>ability.toxic_shot.name</c> gives "Toxic shot".</summary>
    public static string Readable(string key, string translated)
    {
        if (translated != key || key.Split('.') is not [_, { Length: > 0 } id, _]) return translated;
        return char.ToUpperInvariant(id[0]) + id[1..].Replace('_', ' ');
    }
}

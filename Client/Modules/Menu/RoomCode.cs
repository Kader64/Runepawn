using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>Reads the code of a room from what the player writes or pastes.</summary>
internal static class RoomCode
{
    /// <summary>In capital letters, without what cannot be in a code, and not longer than one.</summary>
    public static string Clean(string text) =>
        string.Concat(text.ToUpperInvariant().Where(JoinRoomRequest.CodeCharacters.Contains).Take(JoinRoomRequest.CodeLength));

    /// <summary>A code inside a whole message, or what is left of the text when no word of it is a code.</summary>
    public static string Find(string text)
    {
        var words = text.Split([.. text.Where(c => !char.IsLetterOrDigit(c)).Distinct()], StringSplitOptions.RemoveEmptyEntries);
        // A word in small letters is rather a part of the message.
        return words.FirstOrDefault(word => word.Length == JoinRoomRequest.CodeLength && word.All(JoinRoomRequest.CodeCharacters.Contains)) ?? Clean(text);
    }
}

using System.Security.Cryptography;

namespace Runepawn.Server.GameSession;

/// <summary>Source of dice rolls and draws. Tests replace it to play a chosen match.</summary>
internal interface IRandomness
{
    /// <summary>A number from <paramref name="min"/> to <paramref name="max"/>, both included.</summary>
    int Next(int min, int max);
}

/// <summary>Players cannot predict it from earlier rolls.</summary>
internal sealed class SecureRandomness : IRandomness
{
    public int Next(int min, int max) => RandomNumberGenerator.GetInt32(min, max + 1);
}

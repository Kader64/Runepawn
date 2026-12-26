using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;

namespace Runepawn.Server.Economy;

/// <summary>What one player has and what they have already used today. It has no clock or database.</summary>
internal sealed class Account
{
    public required int Crowns { get; set; }
    public required int Runes { get; set; }
    public int Level { get; set; } = 1;
    public int Points { get; set; }

    /// <summary>The day, in UTC, that the fields below are about.</summary>
    public DateOnly Day { get; set; }
    /// <summary>Pawns that are cheaper today, <c>null</c> until the player first opens the shop. Kept, so that buying one does not bring another.</summary>
    public IReadOnlyList<PawnTypeId>? Today { get; set; }
    public bool HasTakenGift { get; set; }
    public bool HasWonToday { get; set; }
    public int BotMatchesToday { get; set; }

    public Wallet Wallet => new(Crowns, Runes);

    /// <summary>Forgets what belonged to an earlier day.</summary>
    public void StartDay(DateOnly today)
    {
        if (Day == today) return;
        Day = today;
        Today = null;
        HasTakenGift = false;
        HasWonToday = false;
        BotMatchesToday = 0;
    }

    /// <returns><c>false</c> when the player has too little, and then nothing is taken.</returns>
    public bool TryPay(Currency currency, int amount)
    {
        if ((currency == Currency.Crowns ? Crowns : Runes) < amount) return false;
        if (currency == Currency.Crowns) Crowns -= amount;
        else Runes -= amount;
        return true;
    }

    /// <summary>Pays for a finished match, also for the levels reached with it.</summary>
    /// <param name="place">From 0.</param>
    /// <param name="players">Number of seats in the match.</param>
    /// <param name="againstPlayers">Against opponents found by the search. A match with friends pays as one against bots, so that nobody can earn by losing to a friend.</param>
    public (IReadOnlyList<Reward> Rewards, int Points) AddMatch(EconomyBalance balance, int place, int players, bool againstPlayers)
    {
        var matches = balance.Matches;
        var hasWon = place == 0;
        var rewards = new List<Reward>();
        int points;
        if (againstPlayers)
        {
            points = matches.PointsByPlace[players][place];
            rewards.Add(new Reward(RewardReason.Match, matches.CrownsByPlace[players][place], 0));
            if (hasWon && !HasWonToday)
            {
                HasWonToday = true;
                rewards.Add(new Reward(RewardReason.FirstWin, matches.FirstWinCrowns, 0));
            }
        }
        else
        {
            var bots = matches.AgainstBots;
            if (BotMatchesToday >= bots.RewardedPerDay) return ([], 0);
            BotMatchesToday++;
            points = hasWon ? bots.WinPoints : bots.OtherPoints;
            rewards.Add(new Reward(RewardReason.Match, hasWon ? bots.WinCrowns : bots.OtherCrowns, 0));
        }

        Points += points;
        while (Points >= balance.Levels.PointsNeeded(Level))
        {
            Points -= balance.Levels.PointsNeeded(Level);
            Level++;
            rewards.Add(new Reward(
                RewardReason.LevelUp, balance.Levels.CrownsForLevel.GetValueOrDefault(Level, balance.Levels.Crowns), balance.Levels.Runes));
        }

        Crowns += rewards.Sum(reward => reward.Crowns);
        Runes += rewards.Sum(reward => reward.Runes);
        return (rewards, points);
    }

    public PlayerLevel LevelIn(EconomyBalance balance) => new(Level, Points, balance.Levels.PointsNeeded(Level));
}

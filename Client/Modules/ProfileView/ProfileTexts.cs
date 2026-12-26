using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Client.ProfileView;

/// <summary>The texts of the profile that have numbers and dates in them.</summary>
/// <param name="now">For tests.</param>
internal sealed class ProfileTexts(ILocalizer texts, Func<DateTimeOffset>? now = null)
{
    private const int Million = 1_000_000;

    /// <summary>Whole up to a million, then with one digit after the point, so that it always fits its block.</summary>
    public string Number(int value) =>
        value < Million ? Look.Number(value) : texts.Translate("profile.millions", value / Million, value % Million / (Million / 10));

    public string Level(int level) => texts.Translate("profile.level", level);
    public string LevelPoints(PlayerLevel level) => texts.Translate("profile.level.points", Look.Number(level.Points), Look.Number(level.PointsNeeded));
    public string Points(int points) => texts.Translate(points > 0 ? "profile.points" : "profile.points.none", points);

    public string Since(DateTimeOffset date)
    {
        var day = date.ToLocalTime();
        return texts.Translate("profile.since", day.Day, Month(day), day.Year);
    }

    /// <summary>"Today", "yesterday", or the day and the month, by the clock of the phone.</summary>
    public string Day(DateTimeOffset date)
    {
        var day = date.ToLocalTime();
        return ((now?.Invoke() ?? DateTimeOffset.Now).ToLocalTime().Date - day.Date).Days switch
        {
            <= 0 => texts.Translate("profile.day.today"),
            1 => texts.Translate("profile.day.yesterday"),
            _ => texts.Translate("profile.day", day.Day, Month(day)),
        };
    }

    public string Duration(int seconds) => texts.Translate("profile.minutes", Math.Max(1, (int)Math.Round(seconds / 60.0)));

    /// <param name="place"><c>null</c> when it is not known.</param>
    public string Place(int? place) => place is { } known ? $"{known}." : "–";
    public string PlaceName(int place) => texts.Translate("profile.place_" + place);

    public string ModeName(PlayedMatch match) => match.Mode switch
    {
        GameMode.Duel1v1 => texts.Translate("profile.mode.duel"),
        GameMode.FourPlayers => texts.Translate("profile.mode.four"),
        GameMode.Friends => texts.Translate("profile.match.friends"),
        _ => texts.Translate(Plurals.Key("profile.match.bots", match.Bots), match.Bots),
    };

    /// <param name="count"><c>null</c> when there were none.</param>
    public string Matches(int? count) =>
        count is { } matches ? texts.Translate(Plurals.Key("profile.favorites.matches", matches), Look.Number(matches)) : texts.Translate("profile.favorites.none");

    /// <param name="percent"><c>null</c> when no pawn has played enough.</param>
    public string Wins(int? percent) =>
        percent is { } wins ? texts.Translate("profile.favorites.wins", wins) : texts.Translate("profile.favorites.too_few");

    public string NameRules => texts.Translate("profile.name.rules", ChangeNameRequest.MinLength, ChangeNameRequest.MaxLength);

    /// <summary>Hours, and in the last one minutes.</summary>
    public string NameBlocked(TimeSpan left) => left.TotalHours > 1
        ? texts.Translate("profile.name.blocked_hours", (int)Math.Ceiling(left.TotalHours))
        : texts.Translate("profile.name.blocked_minutes", Math.Max(1, (int)Math.Ceiling(left.TotalMinutes)));

    private string Month(DateTimeOffset day) => texts.Translate("profile.month_" + day.Month);
}

using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Client.ProfileView;

/// <param name="Pawns">Owned pawns that are in the game.</param>
internal sealed record CollectionCount(int Pawns, int AllPawns, int Commanders, int AllCommanders);

/// <summary>What the profile shows, without any Godot types.</summary>
internal sealed class ProfileState(IProfileClient profiles, ILoadoutClient loadout, IEconomyClient economy, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private CatalogResponse? _catalog;
    private ProfileResponse? _profile;
    private GameMode? _chosenMode;
    private long _received;
    private bool _reading;

    /// <summary>Raised after every change of the state below.</summary>
    public event Action? Changed;

    public bool IsLoaded => _profile is not null;
    public Error? LoadError { get; private set; }

    // Only after loading.
    public ProfileResponse Profile => _profile!;
    public StatisticsResponse Statistics { get; private set; } = null!;
    public PlayerLevel Level { get; private set; } = null!;
    public CollectionCount Collection { get; private set; } = null!;

    /// <summary>The mode whose matches are shown: the one the player chose, or the one played last.</summary>
    public GameMode Mode
    {
        get => _chosenMode ?? (Statistics.Recent.Count > 0 ? Statistics.Recent[0].Mode : GameMode.Duel1v1);
        set => _chosenMode = value;
    }

    public ModeStatistics Matches => Statistics.Modes.FirstOrDefault(mode => mode.Mode == Mode) ?? new ModeStatistics(Mode, 0, 0, 0, 0, []);

    /// <summary>Until the player can change the name again.</summary>
    public TimeSpan NameBlockedFor
    {
        get
        {
            var left = TimeSpan.FromMilliseconds(Profile.NameChangeInMs) - _time.GetElapsedTime(_received);
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public PawnDefinition? Find(PawnTypeId? id) => _catalog!.Pawns.FirstOrDefault(pawn => pawn.Id == id);
    public CommanderDefinition? Find(CommanderId? id) => _catalog!.Commanders.FirstOrDefault(commander => commander.Id == id);
    public PawnSetId? SetOf(PawnTypeId pawn) => _catalog!.Sets.FirstOrDefault(set => set.Pawns.Contains(pawn))?.Id;

    public static int Percent(int part, int whole) => whole == 0 ? 0 : (int)Math.Round(100.0 * part / whole, MidpointRounding.AwayFromZero);

    /// <summary>Reads everything, also again, e.g. after a match. After a failure what was already shown stays.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_reading) return;
        _reading = true;
        if (!IsLoaded)
        {
            LoadError = null;
            Changed?.Invoke();
        }
        var error = await ReadAsync(cancellationToken);
        _reading = false;
        if (cancellationToken.IsCancellationRequested || (error is not null && IsLoaded)) return;
        LoadError = error;
        Changed?.Invoke();
    }

    /// <returns>Why the server refused, or <c>null</c>.</returns>
    public async Task<Error?> ChangeNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var result = await profiles.ChangeNameAsync(name, cancellationToken);
        if (result.IsSuccess) SetProfile(result.Value);
        else if (result.Error is { Code: ErrorCode.NameChangeBlocked, RetryAfterMs: { } left }) SetProfile(Profile with { NameChangeInMs = left });
        else return result.Error;
        if (!cancellationToken.IsCancellationRequested) Changed?.Invoke();
        return result.Error;
    }

    private async Task<Error?> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var profileTask = profiles.GetProfileAsync(cancellationToken);
            var statisticsTask = profiles.GetStatisticsAsync(cancellationToken);
            var walletTask = economy.GetWalletAsync(cancellationToken);
            var collectionTask = loadout.GetCollectionAsync(cancellationToken);
            // The catalog does not change while the game runs.
            var catalogTask = _catalog is null ? loadout.GetCatalogAsync(cancellationToken) : null;
            await Task.WhenAll(profileTask, statisticsTask, walletTask, collectionTask, catalogTask ?? Task.CompletedTask);

            var (profile, statistics, wallet, collection) = (await profileTask, await statisticsTask, await walletTask, await collectionTask);
            var catalog = catalogTask is null ? null : await catalogTask;
            if ((profile.Error ?? statistics.Error ?? wallet.Error ?? collection.Error ?? catalog?.Error) is { } error) return error;

            _catalog ??= catalog!.Value!;
            Statistics = statistics.Value!;
            Level = wallet.Value!.Level;
            Collection = new CollectionCount(
                _catalog.Pawns.Count(pawn => collection.Value!.Pawns.Contains(pawn.Id)), _catalog.Pawns.Count,
                _catalog.Commanders.Count(commander => collection.Value!.Commanders.Contains(commander.Id)), _catalog.Commanders.Count);
            SetProfile(profile.Value!);
            return null;
        }
        catch (Exception exception)
        {
            return new Error(ErrorCode.Unknown, exception.Message);
        }
    }

    private void SetProfile(ProfileResponse profile)
    {
        _profile = profile;
        _received = _time.GetTimestamp();
    }
}

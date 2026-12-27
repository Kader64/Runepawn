using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>Covers the menu during a search, shows its time and, after a while, what the player can do instead of waiting.</summary>
internal sealed partial class SearchOverlay : Control
{
    /// <summary>How long the found match is celebrated before its screen opens.</summary>
    private const float FoundSeconds = 0.5f;
    /// <summary>Of the offer when it appears.</summary>
    private const float OfferScale = 0.9f;

    private readonly Motion _motion = new(), _offerMotion = new();
    private Label _title = null!;
    private Label _time = null!;
    private Label _note = null!;
    private Label _error = null!;
    private Button _offer = null!;
    private Button _cancel = null!;
    private SearchPlayers _players = null!;
    private PlayerId? _own;

    public event Action? CancelPressed;
    /// <summary>Start with those who wait, or play with a bot, see <see cref="MatchSearch.OffersStart"/> and <see cref="MatchSearch.OffersBot"/>.</summary>
    public event Action? OfferPressed;

    public override void _Ready()
    {
        AddChild(_motion);
        AddChild(_offerMotion);
        _title = GetNode<Label>("%SearchTitle");
        _time = GetNode<Label>("%SearchTime");
        _note = GetNode<Label>("%SearchNote");
        _error = GetNode<Label>("%SearchError");
        _players = GetNode<SearchPlayers>("%SearchPlayers");
        _offer = GetNode<Button>("%Offer");
        _offer.Pressed += () => OfferPressed?.Invoke();
        _cancel = GetNode<Button>("%Cancel");
        _cancel.Pressed += () => CancelPressed?.Invoke();
    }

    /// <param name="own">Stands first among those who wait.</param>
    public void ShowState(MatchSearch search, PlayerSummary? own)
    {
        var (state, error) = (search.State, search.Error);
        _own = own?.Player;
        if (state == SearchState.Joining) _players.Forget();
        var isForFour = search.Mode == GameMode.FourPlayers;
        _title.Text = state switch
        {
            SearchState.Joining or SearchState.Switching => "menu.search.joining",
            SearchState.Cancelling => "menu.search.cancelling",
            SearchState.Found => search.Mode == GameMode.Duel1v1 ? "menu.search.found" : "menu.search.found_four",
            _ => isForFour ? "menu.search.searching_four" : "menu.search.searching",
        };
        _cancel.Disabled = state is not (SearchState.Joining or SearchState.Searching);
        _error.Text = error is null ? "" : $"error.{error.Code}";
        // An error takes the same place.
        _players.Visible = isForFour && error is null && state == SearchState.Searching;
        if (!_players.Visible) return;

        // Until the first message the player is the only one known.
        var waiting = search.Progress?.Players ?? (own is null ? [] : [own]);
        _players.ShowPlayers([.. waiting.OrderByDescending(p => p.Player == own?.Player).Select(p => p.DisplayName)], search.Progress?.PlayersNeeded ?? 4,
            search.Progress?.ReadyToStart is { } ready ? [.. waiting.OrderByDescending(p => p.Player == own?.Player).Select(p => ready.Contains(p.Player))] : []);
    }

    /// <summary>The ring shines with a sound.</summary>
    public void ShowFound(Action done)
    {
        UiSound.Play(this, SoundNames.MatchFound);
        GetNode<RuneRing>("Page/Ring").Flash(FoundSeconds);
        _motion.Play(FoundSeconds, _ => { }, done);
    }

    /// <summary>Call in every frame.</summary>
    public void ShowTime(MatchSearch search)
    {
        _time.Text = Text(search.Elapsed);
        var hasAgreed = _own is { } own && search.Progress?.ReadyToStart?.Contains(own) == true;
        var hasOffer = search.OffersBot || search.OffersStart;
        if (hasOffer && !_offer.Visible) _offerMotion.Play(Motion.PageSeconds, t => Motion.Arrive(_offer, t, OfferScale));
        _offer.Visible = hasOffer;
        _offer.Disabled = hasAgreed;
        _offer.Text = search.OffersBot ? "menu.search.play_bot" : hasAgreed ? "menu.search.agreed" : "menu.search.start_now";
        // An error takes the same place.
        _note.Text = _error.Text != "" ? ""
            : search.OffersBot ? "menu.search.no_opponent"
            // Rounded up, so that it does not stand at zero.
            : search.BotsJoinIn is { } left ? string.Format(Tr("menu.search.bots_join"), Text(TimeSpan.FromSeconds(Math.Ceiling(left.TotalSeconds))))
            : "";

        static string Text(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds:00}";
    }
}

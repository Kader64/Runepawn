using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>What the bar over the board says when something is wrong, and what the player has to do now.</summary>
internal sealed class TurnMessages(ILocalizer localizer, TurnInput input)
{
    /// <param name="warningEndsAt">When the bot takes over from a player who does nothing.</param>
    public BarMessage? Problem(bool isOffline, long? warningEndsAt, long now) =>
        isOffline ? new BarMessage(localizer.Translate("matchview.offline.title"), localizer.Translate("matchview.offline.text"), MessageTone.Problem)
        : warningEndsAt is { } endsAt ? new BarMessage(localizer.Translate("matchview.warning.title"),
            localizer.Translate("matchview.warning.countdown", Math.Max(0, (endsAt - now + 999) / 1000)), MessageTone.Problem)
        : null;

    /// <returns><c>null</c> when the player has nothing to decide.</returns>
    public BarMessage? Decision(GameView? state, CatalogResponse? catalog)
    {
        if (state is not { } view || input.LegalActions.Count == 0) return null;
        if (input.IsOrdering)
            return Say(input.Ordered is null ? "matchview.turn.order_pawn" : "matchview.hint.target",
                Translate(CatalogTexts.CommanderName(view.Seats.First(s => s.Seat == view.ViewerSeat).Commander)));
        if (input.IsTargeting) return Say("matchview.hint.target", AbilityName(view, catalog));
        if (input.Roll is not null) return Say("matchview.action.roll", SureSix(view));
        if (input.EndTurn is not null)
            return Say("matchview.turn.after_move", view.Phase == TurnPhase.ChooseMove ? localizer.Translate("matchview.turn.no_move", view.Roll ?? 0) : "");
        return input.OnlyMove is not null ? Say("matchview.turn.only_move") : Say("matchview.turn.choose", Waiting(view));

        BarMessage Say(string key, string detail = "") => new(localizer.Translate(key), detail, MessageTone.Decision);
    }

    private string AbilityName(GameView view, CatalogResponse? catalog)
    {
        var type = view.Seats.SelectMany(s => s.Pawns).First(p => p.Pawn == input.Selected).Type;
        return catalog?.Pawns.FirstOrDefault(p => p.Id == type) is { } pawn ? Translate(pawn.Ability.NameKey) : "";
    }

    /// <summary>Potions that wait say what the chosen pawn gets.</summary>
    private string Waiting(GameView view)
    {
        var waiting = view.Seats.First(s => s.Seat == view.ViewerSeat).WaitingEffects;
        return waiting.Count == 0 ? ""
            : localizer.Translate("matchview.turn.choose_waiting", string.Join(", ", waiting.Distinct().Select(effect => localizer.Translate(EventPlayer.GivenText(effect)))));
    }

    /// <summary>How far the guaranteed 6 is, while the player waits for a pawn to leave the base.</summary>
    private string SureSix(GameView view) => view.Seats.First(s => s.Seat == view.ViewerSeat).TurnsToSureSix switch
    {
        null => "",
        0 => localizer.Translate("matchview.turn.sure_six"),
        var turns => localizer.Translate("matchview.turn.sure_six_in", turns),
    };

    private string Translate(string key) => CatalogTexts.Readable(key, localizer.Translate(key));
}

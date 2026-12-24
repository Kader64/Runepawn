using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>Turns one server event into what the player sees. Knows no rules.</summary>
internal sealed class EventPlayer(IMatchStage stage, IMatchHud hud, Func<PawnRef, AbilityId?> abilityOf)
{
    public async Task PlayAsync(GameEvent gameEvent, int viewerSeat, CancellationToken cancellation)
    {
        switch (gameEvent)
        {
            case GameStarted started:
                await hud.ShowIntroAsync(started.StartingSeat, cancellation);
                break;

            case TurnStarted turn:
                hud.ShowActiveSeat(turn.Seat);
                await stage.WaitAsync(hud.ShowRound(turn.Round) ? MatchTuning.RoundNewsSeconds : MatchTuning.TurnSeconds, cancellation);
                break;

            case DiceRolled rolled:
                if (rolled.IsSure) hud.Announce("matchview.event.sure_six", Tone(rolled.Seat == viewerSeat));
                await stage.RollDiceAsync(rolled.Seat, rolled.Value, rolled.IsSure, cancellation);
                break;

            case ExtraRollGranted extra:
                hud.Announce("matchview.event.extra_roll", Tone(extra.Seat == viewerSeat));
                if (extra.OnlyFor is { } earner) await ShowOwnAbilityAsync(earner, cancellation);
                break;

            case PawnLeftBase left:
                await stage.LeaveBaseAsync(left.Pawn, left.To, cancellation);
                break;

            case PawnMoved moved:
                if (moved.BonusSteps > 0)
                {
                    hud.Announce("matchview.event.bonus", Tone(moved.Pawn.Seat == viewerSeat), moved.BonusSteps);
                    await ShowOwnAbilityAsync(moved.Pawn, cancellation);
                }
                await stage.MovePawnAsync(moved.Pawn, moved.From, moved.To, cancellation);
                break;

            case PawnTeleported teleported:
                await stage.TeleportAsync([(teleported.Pawn, teleported.To)], cancellation);
                break;

            case PawnsSwapped swapped:
                await stage.TeleportAsync([(swapped.First, swapped.FirstTo), (swapped.Second, swapped.SecondTo)], cancellation);
                break;

            case PawnCaptured captured:
                hud.Announce(CaptureText(captured.Cause), Tone(captured.Pawn.Seat != viewerSeat));
                await stage.CaptureAsync(captured.Pawn, cancellation);
                break;

            case PawnReborn reborn:
                hud.Announce("matchview.event.reborn", Tone(reborn.Pawn.Seat == viewerSeat));
                await stage.RebornAsync(reborn.Pawn, reborn.To, cancellation);
                break;

            case CaptureBlocked saved:
                hud.Announce("matchview.event.capture_blocked", Tone(saved.Pawn.Seat == viewerSeat));
                await stage.WaitAsync(MatchTuning.EffectSeconds, cancellation);
                break;

            case PawnReachedHome home:
                hud.Announce("matchview.event.home", Tone(home.Pawn.Seat == viewerSeat));
                await stage.ReachHomeAsync(home.Pawn, cancellation);
                break;

            case AbilityUsed used:
                hud.Announce(CatalogTexts.AbilityName(used.Ability), Tone(used.Pawn.Seat == viewerSeat));
                await stage.UseAbilityAsync(used.Pawn, used.Ability, used.Target, cancellation);
                break;

            case AbilityBlocked blocked:
                hud.Announce("matchview.event.blocked", Tone(blocked.Pawn.Seat == viewerSeat));
                await stage.UseAbilityAsync(blocked.Pawn, blocked.Ability, null, cancellation);
                break;

            case CommanderUsed commander:
                hud.Announce(CatalogTexts.CommanderName(commander.Commander), Tone(commander.Seat == viewerSeat));
                await stage.UseCommanderAsync(commander.Seat, commander.Commander, commander.Pawn, commander.Target, cancellation);
                break;

            case EffectApplied applied:
                stage.SetEffect(applied.Pawn, applied.Effect.Id, applied.Effect.TurnsLeft);
                await stage.WaitAsync(MatchTuning.EffectSeconds, cancellation);
                break;

            case EffectTicked ticked:
                stage.SetEffect(ticked.Pawn, ticked.Effect, ticked.TurnsLeft);
                break;

            case EffectRemoved removed:
                stage.SetEffect(removed.Pawn, removed.Effect, null);
                if (removed.Reason == EffectRemovalReason.Cured)
                    hud.Announce("matchview.event.cured", Tone(removed.Pawn.Seat == viewerSeat));
                break;

            case WaitingEffectAdded added:
                hud.Announce(WaitingText(added.Effect), Tone(added.Seat == viewerSeat));
                await stage.WaitAsync(MatchTuning.PotionSeconds, cancellation);
                break;

            case WaitingEffectUsed used:
                hud.Announce(EffectText(used.Effect), Tone(used.Seat == viewerSeat));
                await stage.WaitAsync(MatchTuning.EffectSeconds, cancellation);
                break;

            case StacksChanged changed:
                stage.SetStacks(changed.Pawn, changed.Stacks);
                hud.Announce("matchview.event.stacks", Tone(changed.Pawn.Seat == viewerSeat), changed.Stacks);
                // A stack only raises the chance to be reborn. The effect belongs to the rebirth itself.
                if (abilityOf(changed.Pawn) != Abilities.Rebirth) await ShowOwnAbilityAsync(changed.Pawn, cancellation);
                break;

            case TrapPlaced placed:
                stage.PutObject(BoardObjectKind.Trap, placed.TrackIndex, placed.Owner.Seat);
                break;

            case TrapRemoved removed:
                stage.RemoveObject(removed.TrackIndex);
                break;

            case TrapTriggered triggered:
                await stage.UseObjectAsync(triggered.TrackIndex, cancellation);
                break;

            case RunePlaced placed:
                stage.PutObject(BoardObjectKind.Rune, placed.TrackIndex, placed.Owner.Seat);
                break;

            case RuneRemoved removed:
                stage.RemoveObject(removed.TrackIndex);
                break;

            case RuneUsed used:
                hud.Announce(EffectText(StatusEffects.Shield), Tone(used.Pawn.Seat == viewerSeat));
                await stage.UseObjectAsync(used.TrackIndex, cancellation);
                break;

            case PlayerFinished finished:
                hud.ShowFinished(finished.Seat);
                break;

            // TurnEnded needs no picture of its own.
            // An event added by a newer server is skipped: the state after the update is still shown.
        }
    }

    /// <summary>For events which only say that something passive has worked: the effect of the pawn's own ability.</summary>
    private Task ShowOwnAbilityAsync(PawnRef pawn, CancellationToken cancellation) =>
        abilityOf(pawn) is { } ability ? stage.UseAbilityAsync(pawn, ability, null, cancellation) : Task.CompletedTask;

    /// <summary>Every cause has its own text, so a new one needs only a translation.</summary>
    public static string CaptureText(CaptureCause cause) => $"matchview.event.captured_{cause.ToString().ToLowerInvariant()}";

    /// <summary>The effect waits for the next pawn that the player moves.</summary>
    public static string WaitingText(StatusEffectId effect) => $"matchview.event.waiting_{effect}";

    /// <summary>The effect that waited works now.</summary>
    public static string EffectText(StatusEffectId effect) => $"matchview.event.effect_{effect}";

    /// <summary>The effect inside a sentence about who gets it.</summary>
    public static string GivenText(StatusEffectId effect) => $"matchview.turn.given_{effect}";

    private static AnnouncementTone Tone(bool goodForViewer) => goodForViewer ? AnnouncementTone.Good : AnnouncementTone.Bad;
}

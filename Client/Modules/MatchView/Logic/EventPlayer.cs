using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>Turns one server event into what the player sees. Knows no rules.</summary>
internal sealed class EventPlayer(IMatchStage stage, IMatchHud hud)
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
                await stage.WaitAsync(MatchTuning.TurnSeconds, cancellation);
                break;

            case DiceRolled rolled:
                await stage.RollDiceAsync(rolled.Seat, rolled.Value, cancellation);
                break;

            case ExtraRollGranted extra:
                hud.Announce("matchview.event.extra_roll", Tone(extra.Seat == viewerSeat));
                break;

            case PawnLeftBase left:
                await stage.LeaveBaseAsync(left.Pawn, left.To, cancellation);
                break;

            case PawnMoved moved:
                if (moved.BonusSteps > 0)
                {
                    hud.Announce("matchview.event.bonus", Tone(moved.Pawn.Seat == viewerSeat), moved.BonusSteps);
                    await stage.UseAbilityAsync(moved.Pawn, Abilities.Scent, null, cancellation);
                }
                await stage.MovePawnAsync(moved.Pawn, BoardLayout.Path(moved.Pawn.Seat, moved.From, moved.To), cancellation);
                break;

            case PawnTeleported teleported:
                await stage.TeleportAsync([(teleported.Pawn, teleported.To)], cancellation);
                break;

            case PawnsSwapped swapped:
                await stage.TeleportAsync([(swapped.First, swapped.FirstTo), (swapped.Second, swapped.SecondTo)], cancellation);
                break;

            case PawnCaptured captured:
                hud.Announce(captured.Cause switch
                {
                    CaptureCause.Trap => "matchview.event.captured_trap",
                    CaptureCause.Poison => "matchview.event.captured_poison",
                    CaptureCause.Fire => "matchview.event.captured_fire",
                    CaptureCause.Starvation => "matchview.event.captured_starvation",
                    CaptureCause.Siren => "matchview.event.captured_siren",
                    _ => "matchview.event.captured",
                }, Tone(captured.Pawn.Seat != viewerSeat));
                await stage.CaptureAsync(captured.Pawn, cancellation);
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
                await stage.UseCommanderAsync(commander.Commander, cancellation);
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

            case StacksChanged changed:
                hud.Announce("matchview.event.stacks", Tone(changed.Pawn.Seat == viewerSeat), changed.Stacks);
                break;

            case TrapPlaced placed:
                stage.SetTrap(placed.TrackIndex, visible: true);
                break;

            case TrapRemoved removed:
                stage.SetTrap(removed.TrackIndex, visible: false);
                break;

            case TrapTriggered triggered:
                await stage.TriggerTrapAsync(triggered.TrackIndex, cancellation);
                break;

            // TurnEnded needs no picture of its own. The result of GameWon comes with MatchEnded.
            // An event added by a newer server is skipped: the state after the update is still shown.
        }
    }

    private static AnnouncementTone Tone(bool goodForViewer) => goodForViewer ? AnnouncementTone.Good : AnnouncementTone.Bad;
}

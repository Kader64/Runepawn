using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class TurnInputTests
{
    private static readonly PawnRef Wolf = new(0, 0), Wizard = new(0, 1), Trapper = new(0, 2), Enemy = new(1, 0);
    private static readonly PawnLocation Tile = new(PawnZone.Track, 7);

    private readonly TurnInput _input = new();

    [Fact]
    public void Tapping_a_pawn_with_one_move_plays_it()
    {
        Legal(Move(Wolf), Move(Trapper));

        Assert.Equal([Wolf, Trapper], _input.MovablePawns);
        Assert.Equal(new MovePawn(Wolf), _input.TapPawn(Wolf));
        Assert.Null(_input.Selected);
    }

    [Fact]
    public void Only_a_pawn_in_the_start_base_leaves_it()
    {
        PawnState Pawn(PawnRef pawn, PawnZone zone) => new(pawn, PawnTypes.Wolf, new(zone, 0), null, null, false, []);
        var seat = new SeatState(0, Commanders.Oracle, null, [Pawn(Wolf, PawnZone.StartBase), Pawn(Trapper, PawnZone.Track)]);
        _input.Update(new GameView(0, 0, 1, TurnPhase.BeforeRoll, null, [seat], [], []), [Move(Wolf), Move(Trapper)]);

        Assert.True(_input.IsLeaving(Wolf));
        Assert.False(_input.IsLeaving(Trapper));
        Assert.False(_input.IsLeaving(Enemy));
    }

    [Fact]
    public void Pawn_that_can_move_or_be_cured_opens_its_card()
    {
        Legal(Move(Wolf), new(new CurePawn(Wolf), null, []));

        Assert.Null(_input.TapPawn(Wolf));
        Assert.Equal(new MovePawn(Wolf), _input.SelectedMove);
        Assert.Equal(new CurePawn(Wolf), _input.SelectedCure);
    }

    [Fact]
    public void Ability_with_a_target_needs_use_and_then_the_target()
    {
        Legal(Roll(), Use(Wizard, Wolf), Use(Wizard, Trapper));

        Assert.Null(_input.TapPawn(Wizard));
        Assert.Empty(_input.Targets);
        Assert.Null(_input.UseSelected());
        Assert.Equal([Wolf, Trapper], _input.Targets);
        Assert.Null(_input.TapPawn(Enemy));
        Assert.Equal(new UseAbility(Wizard, Trapper), _input.TapPawn(Trapper));
        Assert.False(_input.IsTargeting);
    }

    [Fact]
    public void Looking_at_an_ally_never_uses_an_ability()
    {
        Legal(Roll(), Use(Wizard, Wolf));

        Assert.Null(_input.TapPawn(Wizard));
        Assert.Null(_input.TapPawn(Wolf));
        Assert.Equal(Wolf, _input.Selected);
    }

    [Fact]
    public void Ability_without_a_target_is_used_at_once()
    {
        Legal(Roll(), Use(Trapper, null));
        _input.TapPawn(Trapper);

        Assert.True(_input.CanUseSelected);
        Assert.Equal(new UseAbility(Trapper, null), _input.UseSelected());
    }

    [Fact]
    public void Tapping_the_destination_or_the_captured_enemy_plays_the_only_move_there()
    {
        Legal(new LegalAction(new MovePawn(Wolf), Tile, [Enemy]));

        Assert.Equal(new MovePawn(Wolf), _input.TapTile(Tile));
        Assert.Equal(new MovePawn(Wolf), _input.TapPawn(Enemy));
    }

    [Fact]
    public void Two_moves_to_one_tile_are_never_guessed()
    {
        Legal(new(new MovePawn(Wolf), Tile, [Enemy]), new(new MovePawn(Trapper), Tile, [Enemy]));

        Assert.Null(_input.TapTile(Tile));
        Assert.Null(_input.TapPawn(Enemy));
    }

    [Fact]
    public void Commander_orders_a_pawn_and_then_its_target()
    {
        Legal(Roll(), new(new UseCommander(Wolf, Enemy), null, []), new(new UseCommander(Trapper, null), null, []));
        Assert.True(_input.CanUseCommander);

        Assert.Null(_input.PressCommander());
        Assert.Equal([Wolf, Trapper], _input.MovablePawns);
        Assert.Null(_input.TapPawn(Wolf));
        Assert.Equal([Enemy], _input.Targets);
        Assert.Equal(new UseCommander(Wolf, Enemy), _input.TapPawn(Enemy));
        Assert.False(_input.IsOrdering);

        _input.PressCommander();
        Assert.Equal(new UseCommander(Trapper, null), _input.TapPawn(Trapper));

        _input.PressCommander();
        Assert.Null(_input.TapPawn(Enemy));
        Assert.False(_input.IsOrdering);
    }

    [Fact]
    public void Without_legal_actions_nothing_can_be_sent()
    {
        Legal(Roll(), Use(Wizard, Wolf));
        _input.TapPawn(Wizard);
        _input.UseSelected();

        Legal();

        Assert.False(_input.IsTargeting);
        Assert.Null(_input.Roll);
        Assert.Null(_input.TapPawn(Wolf));
        Assert.Null(_input.UseSelected());
    }

    [Fact]
    public void Only_move_leaves_nothing_else_to_choose()
    {
        Legal(Move(Wolf));
        Assert.Equal(new MovePawn(Wolf), _input.OnlyMove);

        LegalAction[] others = [Move(Trapper), Use(Wizard, null), new(new RerollDice(), null, []), new(new CurePawn(Wolf), null, [])];
        foreach (var other in others)
        {
            Legal(Move(Wolf), other);
            Assert.Null(_input.OnlyMove);
        }
        Legal(Roll());
        Assert.Null(_input.OnlyMove);
    }

    [Fact]
    public void Card_open_since_the_opponents_turn_closes_when_the_pawn_can_do_nothing()
    {
        Legal();
        _input.TapPawn(Enemy);
        Legal(Roll());
        Assert.Null(_input.Selected);

        Legal();
        _input.TapPawn(Wizard);
        Legal(Roll(), Use(Wizard, Wolf));
        Assert.Equal(Wizard, _input.Selected);
    }

    [Theory]
    [InlineData("ability.toxic_shot.name", "ability.toxic_shot.name", "Toxic shot")]
    [InlineData("pawn.wolf.name", "Wilk", "Wilk")]
    public void Missing_catalog_text_is_still_readable(string key, string translated, string expected) =>
        Assert.Equal(expected, CatalogTexts.Readable(key, translated));

    private void Legal(params LegalAction[] actions) =>
        _input.Update(new GameView(0, 0, 1, TurnPhase.BeforeRoll, null, [], [], []), actions);

    private static LegalAction Roll() => new(new RollDice(), null, []);
    private static LegalAction Move(PawnRef pawn) => new(new MovePawn(pawn), new(PawnZone.Track, pawn.Slot), []);
    private static LegalAction Use(PawnRef pawn, PawnRef? target) => new(new UseAbility(pawn, target), null, []);
}

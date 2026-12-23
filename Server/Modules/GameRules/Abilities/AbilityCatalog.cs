using Runepawn.Contracts.Common;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>Connects pawn types with their abilities. A new pawn needs an ability class and an entry here.</summary>
internal sealed class AbilityCatalog(GameBalance balance)
{
    private readonly Dictionary<PawnTypeId, Ability> _abilities = new()
    {
        [PawnTypes.Wolf] = new Scent(balance),
        [PawnTypes.Jester] = new FoolsImmunity(),
        [PawnTypes.Wizard] = new Teleport(),
        [PawnTypes.Poisoner] = new ToxicShot(balance),
        [PawnTypes.Trapper] = new PlaceTrap(),
        [PawnTypes.Assassin] = new Backstab(balance),
    };

    public Ability For(PawnTypeId pawn) =>
        _abilities.TryGetValue(pawn, out var ability) ? ability : throw new ArgumentException($"Unknown pawn type: {pawn}");
}

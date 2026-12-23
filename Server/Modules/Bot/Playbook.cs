using Runepawn.Contracts.Common;
using Runepawn.Server.Bot.AbilityUses;
using Runepawn.Server.Bot.Risks;

namespace Runepawn.Server.Bot;

/// <summary>What the bot knows about a pawn type. The defaults fit a pawn without an ability.</summary>
internal sealed record PawnTraits
{
    public static readonly PawnTraits None = new();

    /// <summary>How the bot judges the use of its ability, <c>null</c> when there is nothing to use.</summary>
    public AbilityUse? Ability { get; init; }

    /// <summary>Dangers for its enemies.</summary>
    public IReadOnlyList<Threat> Threats { get; init; } = [];

    public bool CannotCapture { get; init; }

    /// <summary>Enemy abilities and traps do not work on it.</summary>
    public bool IsImmune { get; init; }

    /// <summary>What one stack is worth, in tiles of progress.</summary>
    public double StackWorth { get; init; }

    /// <summary>Gains a stack for each captured pawn up to this number, which depends on the number of players. <c>null</c> when it gains none.</summary>
    public IReadOnlyDictionary<int, int>? CollectsStacks { get; init; }
}

/// <summary>
/// The bot's knowledge of all pawns, put together from reusable parts like the Rulebook of GameRules. A new pawn whose parts exist
/// needs only an entry here. Without one the bot treats it as a pawn without an ability.
/// </summary>
internal sealed class Playbook
{
    private readonly IReadOnlyDictionary<PawnTypeId, PawnTraits> _pawns;

    /// <summary>How the bot judges the orders of commanders. None gives orders yet.</summary>
    private readonly IReadOnlyDictionary<CommanderId, AbilityUse> _orders;

    public Playbook(BotWeights weights, BotBalance balance, IReadOnlyDictionary<CommanderId, AbilityUse>? orders = null)
    {
        _orders = orders ?? new Dictionary<CommanderId, AbilityUse>();
        Risks = [new EnemyRoll(weights), new PoisonRunsOut(weights), new TrapsAhead(weights)];
        _pawns = new Dictionary<PawnTypeId, PawnTraits>
        {
            [PawnTypes.Jester] = new() { CannotCapture = true, IsImmune = true },
            [PawnTypes.Wizard] = new() { Ability = new SwapWithAlly() },
            [PawnTypes.Poisoner] = new() { Ability = new HarmEnemy(StatusEffects.Poison, balance.PoisonTurns) },
            [PawnTypes.Trapper] = new() { Ability = new SetTrap() },
            [PawnTypes.Assassin] = new() { Ability = new Reposition() },
            [PawnTypes.Inferno] = new() { Threats = [new FireAround(balance)], StackWorth = weights.Stack },
            [PawnTypes.SoulCollector] = new() { StackWorth = weights.Stack, CollectsStacks = balance.Souls },
            [PawnTypes.Chivalry] = new() { Ability = new Rush(balance.StunTurns), Threats = [new ChargeAhead(weights)] },
            [PawnTypes.Famine] = new() { Threats = [new CaptureOnReachingHome(weights, balance)] },
            [PawnTypes.Siren] = new() { Threats = [new PullTowards(weights, balance)] },
        };
    }

    /// <summary>Checked for every pawn on the track.</summary>
    public IReadOnlyList<Risk> Risks { get; }

    /// <returns><c>null</c> when the bot does not know the order.</returns>
    public AbilityUse? OrderOf(CommanderId commander) => _orders.GetValueOrDefault(commander);

    public PawnTraits Of(PawnTypeId type) => _pawns.GetValueOrDefault(type, PawnTraits.None);
}

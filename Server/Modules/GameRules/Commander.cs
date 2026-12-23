using Runepawn.Contracts.Common;
using Runepawn.Server.GameRules.Abilities.Passive;

namespace Runepawn.Server.GameRules;

/// <param name="CanReroll">The player may repeat a roll. The limits come from the loadout definition.</param>
/// <param name="Passives">Work for every pawn of the player, next to the pawn's own ability.</param>
internal sealed record Commander(CommanderId Id, bool CanReroll, IReadOnlyList<PassivePart> Passives);

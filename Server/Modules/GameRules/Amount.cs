using System.Text.Json;

namespace Runepawn.Server.GameRules;

/// <summary>How many of the possible pawns: a fixed number, <c>"half"</c> rounded up, or <c>"all"</c>.</summary>
internal sealed class Amount
{
    private readonly Func<int, int> _of;

    private Amount(Func<int, int> of) => _of = of;

    public int Of(int total) => _of(total);

    /// <summary>Returns <c>null</c> when the value is none of the three.</summary>
    public static Amount? Parse(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number when value.TryGetInt32(out var number) && number > 0 => new Amount(total => Math.Min(number, total)),
        JsonValueKind.String when value.GetString() == "half" => new Amount(total => (total + 1) / 2),
        JsonValueKind.String when value.GetString() == "all" => new Amount(total => total),
        _ => null,
    };
}

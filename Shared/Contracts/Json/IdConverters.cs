using System.Text.Json;
using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Json;

/// <summary>Writes the id as plain text instead of an object with a <c>value</c> field.</summary>
public abstract class GuidIdConverter<T>(Func<Guid, T> create, Func<T, Guid> getValue) : JsonConverter<T> where T : struct
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => create(reader.GetGuid());
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(getValue(value));
}

/// <inheritdoc cref="GuidIdConverter{T}"/>
public abstract class StringIdConverter<T>(Func<string, T> create, Func<T, string> getValue) : JsonConverter<T> where T : struct
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetString() is { Length: > 0 } value ? create(value) : throw new JsonException("Empty id.");

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        writer.WriteStringValue(getValue(value) ?? throw new JsonException("Empty id."));
}

public sealed class PlayerIdConverter() : GuidIdConverter<PlayerId>(v => new(v), id => id.Value);
public sealed class MatchIdConverter() : GuidIdConverter<MatchId>(v => new(v), id => id.Value);
public sealed class PawnTypeIdConverter() : StringIdConverter<PawnTypeId>(v => new(v), id => id.Value);
public sealed class PawnSetIdConverter() : StringIdConverter<PawnSetId>(v => new(v), id => id.Value);
public sealed class AbilityIdConverter() : StringIdConverter<AbilityId>(v => new(v), id => id.Value);
public sealed class CommanderIdConverter() : StringIdConverter<CommanderId>(v => new(v), id => id.Value);
public sealed class StatusEffectIdConverter() : StringIdConverter<StatusEffectId>(v => new(v), id => id.Value);

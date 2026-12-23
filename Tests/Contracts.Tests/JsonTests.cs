using System.Buffers;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Protocol;
using Microsoft.Extensions.Options;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Match;
using Xunit;

namespace Runepawn.Contracts.Tests;

public class JsonTests
{
    private static readonly Type[] ContractTypes = typeof(Message).Assembly.GetTypes();

    public static TheoryData<int, string> AllSamples()
    {
        var data = new TheoryData<int, string>();
        foreach (var (index, sample) in Everything.Index())
            data.Add(index, sample.GetType().Name);
        return data;
    }

    private static IReadOnlyList<object> Everything => [.. Samples.Messages, .. Samples.Persisted];

    [Theory]
    [MemberData(nameof(AllSamples))]
    public void Survives_write_and_read(int index, string typeName)
    {
        var original = Everything[index];
        Assert.Equal(typeName, original.GetType().Name);

        var json = JsonSerializer.Serialize(original, original.GetType(), ContractsJson.Options);
        var restored = JsonSerializer.Deserialize(json, original.GetType(), ContractsJson.Options);

        Assert.Equivalent(original, restored, strict: true);
        // Assert.Equivalent does not compare types, so the second write detects a wrong derived class.
        Assert.Equal(json, JsonSerializer.Serialize(restored, original.GetType(), ContractsJson.Options));
    }

    [Fact]
    public void Every_message_has_a_sample()
    {
        AssertCovers<Message>(Samples.Messages);
        AssertCovers<ServerMessage>(Samples.ServerMessages);
        AssertCovers<GameEvent>(Samples.Events);
        AssertCovers<GameAction>(Samples.Actions);
    }

    private static void AssertCovers<TBase>(IEnumerable<TBase> samples)
    {
        var expected = ConcreteTypes(typeof(TBase)).Select(t => t.Name).Order();
        Assert.Equal(expected, samples.Select(s => s!.GetType().Name).Distinct().Order());
    }

    [Theory]
    [InlineData(typeof(ServerMessage))]
    [InlineData(typeof(GameEvent))]
    [InlineData(typeof(GameAction))]
    public void Every_derived_type_has_a_unique_discriminator(Type baseType)
    {
        var registered = baseType.GetCustomAttributes<JsonDerivedTypeAttribute>().ToList();

        Assert.Equal(ConcreteTypes(baseType).Select(t => t.Name).Order(), registered.Select(r => r.DerivedType.Name).Order());
        Assert.Equal(registered.Count, registered.Select(r => r.TypeDiscriminator).Distinct().Count());
    }

    private static IEnumerable<Type> ConcreteTypes(Type baseType) =>
        ContractTypes.Where(t => !t.IsAbstract && t.IsSubclassOf(baseType));

    [Fact]
    public void Every_message_carries_the_protocol_version()
    {
        foreach (var message in Samples.Messages)
        {
            var json = JsonSerializer.SerializeToNode(message, message.GetType(), ContractsJson.Options)!.AsObject();
            Assert.Equal(ProtocolVersion.Current, (int)json["version"]!);

            json.Remove("version");
            Assert.Throws<JsonException>(() => json.Deserialize(message.GetType(), ContractsJson.Options));
        }
    }

    [Fact]
    public void Wire_format_is_stable()
    {
        var match = new MatchId(Guid.Parse("0198a000-0000-7000-8000-000000000003"));
        var request = new SubmitActionRequest(match, 7, new UseAbility(new PawnRef(0, 1), null));

        Assert.Equal(
            """{"match":"0198a000-0000-7000-8000-000000000003","actionNumber":7,"action":{"type":"useAbility","pawn":{"seat":0,"slot":1},"target":null},"version":1}""",
            JsonSerializer.Serialize(request, ContractsJson.Options));
        Assert.Contains("\"code\":\"IllegalAction\"",
            JsonSerializer.Serialize(new HubReply(new Error(ErrorCode.IllegalAction)), ContractsJson.Options));
    }

    [Theory]
    [InlineData("""{"version":1,"match":"0198a000-0000-7000-8000-000000000003","actionNumber":1}""")]
    [InlineData("""{"version":1,"match":"0198a000-0000-7000-8000-000000000003","actionNumber":1,"action":null}""")]
    [InlineData("""{"version":1,"match":"0198a000-0000-7000-8000-000000000003","actionNumber":1,"action":{"type":"cheat"}}""")]
    [InlineData("""{"version":1,"match":"0198a000-0000-7000-8000-000000000003","actionNumber":1,"action":{"type":"movePawn"}}""")]
    [InlineData("""{"version":1,"match":"to-nie-guid","actionNumber":1,"action":{"type":"rollDice"}}""")]
    public void Malformed_action_is_rejected(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SubmitActionRequest>(json, ContractsJson.Options));

    [Fact]
    public void Discriminator_does_not_have_to_come_first()
    {
        var action = JsonSerializer.Deserialize<SubmitActionRequest>(
            """{"action":{"pawn":{"slot":2,"seat":1},"type":"movePawn"},"actionNumber":1,"match":"0198a000-0000-7000-8000-000000000003","version":1}""",
            ContractsJson.Options)!.Action;

        Assert.Equal(new MovePawn(new PawnRef(1, 2)), action);
    }

    [Fact]
    public void Server_messages_survive_the_real_SignalR_protocol()
    {
        var hubOptions = new JsonHubProtocolOptions();
        ContractsJson.Configure(hubOptions.PayloadSerializerOptions);
        var protocol = new JsonHubProtocol(Options.Create(hubOptions));

        foreach (var message in Samples.ServerMessages)
        {
            var bytes = protocol.GetMessageBytes(new InvocationMessage(GameHub.Receive, [new ServerEnvelope(message)]));
            var input = new ReadOnlySequence<byte>(bytes);
            Assert.True(protocol.TryParseMessage(ref input, new ReceiveBinder(), out var parsed));

            var envelope = Assert.IsType<ServerEnvelope>(Assert.Single(Assert.IsType<InvocationMessage>(parsed).Arguments));
            Assert.IsType(message.GetType(), envelope.Message);
            Assert.Equivalent(message, envelope.Message, strict: true);
        }
    }

    [Fact]
    public void Secrets_do_not_leak_through_ToString()
    {
        foreach (var message in Samples.Messages.Where(m => m is GuestLoginRequest or RefreshTokenRequest or LogoutRequest or AuthResponse))
        {
            var text = message.ToString();
            Assert.DoesNotContain("sekret", text);
            Assert.DoesNotContain("odswiezanie", text);
            Assert.DoesNotContain("dostep", text);
        }
    }

    private sealed class ReceiveBinder : IInvocationBinder
    {
        public IReadOnlyList<Type> GetParameterTypes(string methodName) => [typeof(ServerEnvelope)];
        public Type GetReturnType(string invocationId) => typeof(HubReply);
        public Type GetStreamItemType(string streamId) => throw new NotSupportedException();
    }
}

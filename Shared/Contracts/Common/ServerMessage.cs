using System.Text.Json.Serialization;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Contracts.Common;

/// <summary>
/// Message from the server to one player. Network publishes it unchanged on the client bus, under its concrete type.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SearchStarted), "searchStarted")]
[JsonDerivedType(typeof(SearchProgress), "searchProgress")]
[JsonDerivedType(typeof(SearchCancelled), "searchCancelled")]
[JsonDerivedType(typeof(SearchFailed), "searchFailed")]
[JsonDerivedType(typeof(RoomChanged), "roomChanged")]
[JsonDerivedType(typeof(MatchReady), "matchReady")]
[JsonDerivedType(typeof(MatchSnapshot), "matchSnapshot")]
[JsonDerivedType(typeof(MatchUpdate), "matchUpdate")]
[JsonDerivedType(typeof(InactivityWarning), "inactivityWarning")]
[JsonDerivedType(typeof(SeatControlChanged), "seatControlChanged")]
[JsonDerivedType(typeof(MatchEnded), "matchEnded")]
[JsonDerivedType(typeof(MatchRewarded), "matchRewarded")]
public abstract record ServerMessage : IClientEvent;

/// <summary>
/// Envelope for <see cref="ServerMessage"/>. It is required: SignalR serializes an argument by its
/// runtime type, so a message sent without the envelope would lose its <c>type</c> field.
/// </summary>
public sealed record ServerEnvelope(ServerMessage Message) : Message;

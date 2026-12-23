using System.Text.Json.Serialization;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Contracts.Common;

/// <summary>
/// Wiadomość serwera do jednego gracza. Network publikuje ją na szynie klienta bez zmian, pod jej konkretnym typem.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SearchStarted), "searchStarted")]
[JsonDerivedType(typeof(SearchCancelled), "searchCancelled")]
[JsonDerivedType(typeof(SearchFailed), "searchFailed")]
[JsonDerivedType(typeof(MatchReady), "matchReady")]
[JsonDerivedType(typeof(MatchSnapshot), "matchSnapshot")]
[JsonDerivedType(typeof(MatchUpdate), "matchUpdate")]
[JsonDerivedType(typeof(InactivityWarning), "inactivityWarning")]
[JsonDerivedType(typeof(SeatControlChanged), "seatControlChanged")]
[JsonDerivedType(typeof(MatchEnded), "matchEnded")]
public abstract record ServerMessage : IClientEvent;

/// <summary>
/// Koperta na <see cref="ServerMessage"/>. Jest konieczna: SignalR zapisuje argument według jego
/// rzeczywistego typu, więc wiadomość wysłana bez koperty straciłaby pole <c>type</c>.
/// </summary>
public sealed record ServerEnvelope(ServerMessage Message) : Message;

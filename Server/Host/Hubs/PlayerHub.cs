using Microsoft.AspNetCore.SignalR;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Server.Host.Auth;

namespace Runepawn.Server.Host.Hubs;

/// <summary>
/// The hub described by <see cref="GameHub"/>. It only passes calls to modules. The calls do not take the connection's
/// cancellation token, so a lost connection cannot stop a module halfway through a change.
/// </summary>
internal sealed class PlayerHub(
    PlayerConnections connections,
    IServerEventBus events,
    Module<IMatchmakingService> matchmaking,
    Module<IRoomService> rooms,
    Module<IGameSessionService> matches) : Hub
{
    private PlayerId Player => Context.User.GetPlayerId();
    private ConnectionCalls Calls => (ConnectionCalls)Context.Items[typeof(ConnectionCalls)]!;

    public override async Task OnConnectedAsync()
    {
        Context.Items[typeof(ConnectionCalls)] = new ConnectionCalls();
        if (connections.AddAndCheckFirst(Player)) await events.PublishAsync(new PlayerConnected(Player));
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // SignalR does not wait for a call in progress. Without this, Matchmaking could remove a player from the queue
        // first and add them afterwards, for good.
        await Calls.CloseAsync();
        if (connections.RemoveAndCheckLast(Player))
            await events.PublishAsync(new PlayerDisconnected(Player));
    }

    [HubMethodName(GameHub.JoinQueue)]
    public Task<HubReply> JoinQueue(JoinQueueRequest request) =>
        Calls.RunAsync(() => matchmaking.Service.JoinQueueAsync(Player, request));

    [HubMethodName(GameHub.LeaveQueue)]
    public Task<HubReply> LeaveQueue(LeaveQueueRequest request) =>
        Calls.RunAsync(() => matchmaking.Service.LeaveQueueAsync(Player));

    [HubMethodName(GameHub.StartNow)]
    public Task<HubReply> StartNow(StartNowRequest request) =>
        Calls.RunAsync(() => matchmaking.Service.StartNowAsync(Player));

    [HubMethodName(GameHub.CreateRoom)]
    public Task<HubReply> CreateRoom(CreateRoomRequest request) =>
        Calls.RunAsync(() => rooms.Service.CreateRoomAsync(Player));

    [HubMethodName(GameHub.JoinRoom)]
    public Task<HubReply> JoinRoom(JoinRoomRequest request) =>
        Calls.RunAsync(() => rooms.Service.JoinRoomAsync(Player, request));

    [HubMethodName(GameHub.LeaveRoom)]
    public Task<HubReply> LeaveRoom(LeaveRoomRequest request) =>
        Calls.RunAsync(() => rooms.Service.LeaveRoomAsync(Player));

    [HubMethodName(GameHub.SetReady)]
    public Task<HubReply> SetReady(SetReadyRequest request) =>
        Calls.RunAsync(() => rooms.Service.SetReadyAsync(Player, request));

    [HubMethodName(GameHub.SetRoomBots)]
    public Task<HubReply> SetRoomBots(SetRoomBotsRequest request) =>
        Calls.RunAsync(() => rooms.Service.SetBotsAsync(Player, request));

    [HubMethodName(GameHub.RemoveFromRoom)]
    public Task<HubReply> RemoveFromRoom(RemoveFromRoomRequest request) =>
        Calls.RunAsync(() => rooms.Service.RemovePlayerAsync(Player, request));

    [HubMethodName(GameHub.StartRoom)]
    public Task<HubReply> StartRoom(StartRoomRequest request) =>
        Calls.RunAsync(() => rooms.Service.StartRoomAsync(Player));

    [HubMethodName(GameHub.JoinMatch)]
    public Task<HubReply> JoinMatch(JoinMatchRequest request) =>
        Calls.RunAsync(() => matches.Service.JoinMatchAsync(Player, request));

    [HubMethodName(GameHub.SubmitAction)]
    public Task<HubReply> SubmitAction(SubmitActionRequest request) =>
        Calls.RunAsync(() => matches.Service.SubmitActionAsync(Player, request));

    [HubMethodName(GameHub.ConfirmPresence)]
    public Task<HubReply> ConfirmPresence(ConfirmPresenceRequest request) =>
        Calls.RunAsync(() => matches.Service.ConfirmPresenceAsync(Player, request));

    [HubMethodName(GameHub.LeaveMatch)]
    public Task<HubReply> LeaveMatch(LeaveMatchRequest request) =>
        Calls.RunAsync(() => matches.Service.LeaveMatchAsync(Player, request));
}

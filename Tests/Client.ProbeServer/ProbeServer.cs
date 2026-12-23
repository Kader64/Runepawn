using Microsoft.AspNetCore.SignalR;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.ProbeServer;

/// <summary>
/// The smallest server that speaks the real protocol, for the client connection test. It keeps nothing,
/// accepts everyone and is never deployed.
/// </summary>
public static class ProbeServer
{
    public static WebApplication Create(string url)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(url);
        builder.Services.ConfigureHttpJsonOptions(options => ContractsJson.Configure(options.SerializerOptions));
        builder.Services.AddSignalR().AddJsonProtocol(options => ContractsJson.Configure(options.PayloadSerializerOptions));

        var app = builder.Build();
        app.MapGet(ApiRoutes.Health, () => Results.Ok());
        app.MapPost(ApiRoutes.GuestLogin, (GuestLoginRequest _) =>
            new AuthResponse(PlayerId.New(), "Probe", "probe", DateTimeOffset.UtcNow.AddMinutes(5), "probe"));
        app.MapHub<ProbeHub>(GameHub.Route);
        return app;
    }

    public static void Main(string[] args) => Create(args.FirstOrDefault() ?? "http://0.0.0.0:8080").Run();
}

internal sealed class ProbeHub : Hub
{
    public async Task<HubReply> JoinQueue(JoinQueueRequest request)
    {
        await Clients.Caller.SendAsync(GameHub.Receive, new ServerEnvelope(new SearchStarted(request.Mode)));
        return new HubReply((Error?)null);
    }

    public HubReply LeaveQueue(LeaveQueueRequest _) => new((Error?)null);
}

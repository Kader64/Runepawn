using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Json;

namespace Runepawn.Client.App.Diagnostics;

internal enum ProbeStep
{
    Health,
    GuestLogin,
    Hub,
    HubMessage,
}

/// <param name="Detail">For the developer, not translated.</param>
internal sealed record ProbeResult(ProbeStep Step, bool Passed, string Detail);

/// <summary>
/// Checks on a real device that REST and SignalR work with the shared JSON settings. A developer tool:
/// the game itself connects through the Network module.
/// </summary>
internal static class ConnectionProbe
{
    private static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Runs every step even when an earlier one failed, because each failure says something different.</summary>
    public static async IAsyncEnumerable<ProbeResult> RunAsync(Uri server)
    {
        using var http = new HttpClient { BaseAddress = server, Timeout = StepTimeout };

        yield return await StepAsync(ProbeStep.Health, async _ =>
        {
            using var response = await http.GetAsync(ApiRoutes.Health);
            response.EnsureSuccessStatusCode();
            return $"HTTP {(int)response.StatusCode}";
        });

        string? token = null;
        yield return await StepAsync(ProbeStep.GuestLogin, async cancellation =>
        {
            // A throwaway account: the real device secret belongs to Network.
            var request = new GuestLoginRequest(Guid.NewGuid(), Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            using var response = await http.PostAsJsonAsync(ApiRoutes.GuestLogin, request, ContractsJson.Options, cancellation);
            response.EnsureSuccessStatusCode();
            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(ContractsJson.Options, cancellation);
            token = auth!.AccessToken;
            return auth.DisplayName;
        });

        var received = new TaskCompletionSource<ServerMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(server, GameHub.Route), options => options.AccessTokenProvider = () => Task.FromResult(token))
            .AddJsonProtocol(options => ContractsJson.Configure(options.PayloadSerializerOptions))
            .Build();
        hub.On<ServerEnvelope>(GameHub.Receive, envelope => received.TrySetResult(envelope.Message));

        var connected = await StepAsync(ProbeStep.Hub, async cancellation =>
        {
            await hub.StartAsync(cancellation);
            return hub.State.ToString();
        });
        yield return connected;
        if (!connected.Passed) yield break;

        yield return await StepAsync(ProbeStep.HubMessage, async cancellation =>
        {
            var reply = await hub.InvokeAsync<HubReply>(
                GameHub.JoinQueue, new Contracts.Matchmaking.JoinQueueRequest(Contracts.Matchmaking.GameMode.Duel1v1), cancellation);
            if (reply.Error is { } error) return $"HubReply: {error.Code}";
            var message = await received.Task.WaitAsync(cancellation);
            await hub.InvokeAsync<HubReply>(
                GameHub.LeaveQueue, new Contracts.Matchmaking.LeaveQueueRequest(), cancellation);
            return message.GetType().Name;
        });
    }

    private static async Task<ProbeResult> StepAsync(ProbeStep step, Func<CancellationToken, Task<string>> run)
    {
        using var timeout = new CancellationTokenSource(StepTimeout);
        try
        {
            return new ProbeResult(step, true, await run(timeout.Token));
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode code)
        {
            return new ProbeResult(step, false, $"HTTP {(int)code}");
        }
        catch (Exception exception)
        {
            return new ProbeResult(step, false, $"{exception.GetType().Name}: {exception.Message}");
        }
    }
}

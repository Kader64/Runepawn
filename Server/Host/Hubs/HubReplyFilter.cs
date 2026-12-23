using Microsoft.AspNetCore.SignalR;
using Runepawn.Contracts.Common;
using Runepawn.Server.Host.Rest;

namespace Runepawn.Server.Host.Hubs;

/// <summary>Rejects unsupported message versions and turns exceptions into a <see cref="HubReply"/> with an error code.</summary>
internal sealed class HubReplyFilter(ILogger<HubReplyFilter> logger) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        if (Errors.FindVersionError(invocationContext.HubMethodArguments) is { } versionError)
            return new HubReply(versionError);

        try
        {
            return await next(invocationContext);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Hub method {Method} failed.", invocationContext.HubMethodName);
            return new HubReply(Errors.FromException(exception));
        }
    }
}

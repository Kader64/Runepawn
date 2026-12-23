using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Runepawn.Contracts.Common;

namespace Runepawn.Server.Host.Rest;

/// <summary>Limits the requests that need no token, so that nobody can fill the database with accounts.</summary>
internal static class LoginLimit
{
    public const string Policy = "login";

    /// <summary>
    /// From one address. A player sends a few in an hour, but many players can share an address: behind Docker or a proxy they all do.
    /// </summary>
    public const int RequestsPerMinute = 120;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static void AddLoginLimit(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = RequestsPerMinute, Window = Window }));
        options.OnRejected = async (rejected, _) =>
        {
            var wait = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var left) ? left : Window;
            var error = new Error(ErrorCode.ServerUnavailable, "Too many logins from this address.", (int)wait.TotalMilliseconds);
            await Errors.ToResponse(error, StatusCodes.Status429TooManyRequests).ExecuteAsync(rejected.HttpContext);
        };
    });
}

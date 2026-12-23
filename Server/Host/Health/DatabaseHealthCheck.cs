using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using Runepawn.Contracts.Common;

namespace Runepawn.Server.Host.Health;

/// <summary>Checks that PostgreSQL answers.</summary>
internal sealed class DatabaseHealthCheck(string connectionString) : IHealthCheck, IAsyncDisposable
{
    private readonly NpgsqlDataSource _database = NpgsqlDataSource.Create(connectionString);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var command = _database.CreateCommand("SELECT 1");
        await command.ExecuteScalarAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();
}

internal static class HealthEndpoint
{
    public static void MapHealth(this IEndpointRouteBuilder app) =>
        app.MapHealthChecks(ApiRoutes.Health, new HealthCheckOptions
        {
            ResponseWriter = (context, report) => report.Status == HealthStatus.Healthy
                ? context.Response.WriteAsync(nameof(HealthStatus.Healthy))
                : context.Response.WriteAsJsonAsync(
                    new ErrorResponse(new Error(ErrorCode.ServerUnavailable, "The database does not answer."))),
        }).AllowAnonymous();
}

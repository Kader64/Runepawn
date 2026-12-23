using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Json;

namespace Runepawn.Client.Network;

/// <summary>Sends one REST request and turns every failure into an <see cref="Error"/>. Knows nothing about sessions.</summary>
internal sealed class RestClient(NetworkOptions options) : IDisposable
{
    private readonly HttpClient _http = new() { BaseAddress = options.ServerUrl, Timeout = options.CallTimeout };

    public async Task<Result<T>> SendAsync<T>(
        HttpMethod method, string route, Message? body, string? accessToken, CancellationToken cancellationToken) where T : class
    {
        using var request = new HttpRequestMessage(method, route);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: ContractsJson.Options);
        if (accessToken is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return await ReadErrorAsync<T>(response, cancellationToken);
            return await response.Content.ReadFromJsonAsync<T>(ContractsJson.Options, cancellationToken) is { } value
                ? Result<T>.Ok(value)
                : Result<T>.Fail(ErrorCode.Unknown, "Empty response.");
        }
        catch (JsonException exception)
        {
            return Result<T>.Fail(ErrorCode.Unknown, exception.Message);
        }
        catch (Exception exception) when (IsConnectionFailure(exception, cancellationToken))
        {
            return Result<T>.Fail(ErrorCode.NoConnection, exception.Message);
        }
    }

    /// <summary>For requests whose answer changes nothing for the client.</summary>
    public async Task SendAndForgetAsync(string route, Message body, string accessToken, TimeSpan timeout)
    {
        using var limit = new CancellationTokenSource(timeout);
        using var request = new HttpRequestMessage(HttpMethod.Post, route);
        request.Content = JsonContent.Create(body, body.GetType(), options: ContractsJson.Options);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        try
        {
            using var response = await _http.SendAsync(request, limit.Token);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
        }
    }

    public void Dispose() => _http.Dispose();

    /// <summary>A timeout also arrives as a cancellation, but not one that the caller asked for.</summary>
    private static bool IsConnectionFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or System.IO.IOException ||
        exception is OperationCanceledException && !cancellationToken.IsCancellationRequested;

    private static async Task<Result<T>> ReadErrorAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(ContractsJson.Options, cancellationToken);
            if (body is not null) return Result<T>.Fail(body.Error.Code, body.Error.Detail);
        }
        catch (JsonException)
        {
            // Not from our server, e.g. an error page of a proxy. The status has to be enough.
        }

        var code = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => ErrorCode.Unauthorized,
            HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout =>
                ErrorCode.ServerUnavailable,
            _ => ErrorCode.Unknown,
        };
        return Result<T>.Fail(code, $"HTTP {(int)response.StatusCode}");
    }
}

using System.Net;
using System.Net.Http.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Json;
using Xunit;

namespace Runepawn.Server.Host.Tests;

internal static class Assertions
{
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(ContractsJson.Options))!;
    }

    public static async Task AssertErrorAsync(this HttpResponseMessage response, HttpStatusCode status, ErrorCode code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(ContractsJson.Options);
        Assert.Equal(code, body!.Error.Code);
    }

    public static async Task EventuallyAsync(Func<bool> condition)
    {
        for (var i = 0; i < 250 && !condition(); i++) await Task.Delay(20);
        Assert.True(condition(), "The condition was not met within 5 s.");
    }
}

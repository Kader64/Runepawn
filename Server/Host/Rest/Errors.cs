using Microsoft.AspNetCore.Diagnostics;
using Runepawn.Contracts.Common;

namespace Runepawn.Server.Host.Rest;

/// <summary>Every REST response with a 4xx or 5xx status carries an <see cref="ErrorResponse"/>.</summary>
internal static class Errors
{
    public static int StatusOf(ErrorCode code) => code switch
    {
        ErrorCode.InvalidRequest or ErrorCode.UnsupportedVersion or ErrorCode.InvalidName => StatusCodes.Status400BadRequest,
        ErrorCode.Unauthorized or ErrorCode.InvalidDeviceCredentials or ErrorCode.InvalidRefreshToken =>
            StatusCodes.Status401Unauthorized,
        ErrorCode.NotMatchParticipant => StatusCodes.Status403Forbidden,
        ErrorCode.MatchNotFound => StatusCodes.Status404NotFound,
        ErrorCode.Unknown => StatusCodes.Status500InternalServerError,
        ErrorCode.ServerUnavailable => StatusCodes.Status503ServiceUnavailable,
        // The rest are requests that are well formed but not possible in the player's current state.
        _ => StatusCodes.Status409Conflict,
    };

    public static IResult ToResponse(Error error, int? status = null) =>
        Results.Json(new ErrorResponse(error), statusCode: status ?? StatusOf(error.Code));

    public static Error FromException(Exception? exception) =>
        new(exception is ModuleMissingException ? ErrorCode.ServerUnavailable : ErrorCode.Unknown);

    public static Error? FindVersionError(IEnumerable<object?> arguments) =>
        arguments.OfType<Message>().FirstOrDefault(m => m.Version != ProtocolVersion.Current) is { } message
            ? new Error(ErrorCode.UnsupportedVersion, $"Version {message.Version} is not supported, use {ProtocolVersion.Current}.")
            : null;

    public static void UseErrorResponses(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = context =>
                ToResponse(FromException(context.Features.Get<IExceptionHandlerFeature>()?.Error)).ExecuteAsync(context),
        });

        // Fills in the body when ASP.NET itself rejects a request, e.g. a missing token or malformed JSON.
        app.UseStatusCodePages(pages =>
        {
            var response = pages.HttpContext.Response;
            var code = response.StatusCode switch
            {
                StatusCodes.Status401Unauthorized => ErrorCode.Unauthorized,
                >= 500 => ErrorCode.Unknown,
                _ => ErrorCode.InvalidRequest,
            };
            return response.WriteAsJsonAsync(new ErrorResponse(new Error(code)));
        });
    }
}

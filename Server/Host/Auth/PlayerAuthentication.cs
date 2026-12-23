using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;

namespace Runepawn.Server.Host.Auth;

/// <summary>Validates the tokens that Identity issues. Both sides read the same <see cref="JwtSettings"/>.</summary>
internal static class PlayerAuthentication
{
    private const string PlayerIdClaim = "sub";
    private const int MinimumKeyBytes = 32;

    public static void AddPlayerAuthentication(this IServiceCollection services)
    {
        services.AddOptions<JwtSettings>()
            .BindConfiguration(JwtSettings.SectionName)
            .Validate(jwt => jwt.Issuer != "" && jwt.Audience != "", "Jwt:Issuer and Jwt:Audience must be set.")
            .Validate(HasStrongKey, $"Jwt__SigningKey must be at least {MinimumKeyBytes} random bytes in Base64.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwt) => Configure(options, jwt.Value));
    }

    public static PlayerId? FindPlayerId(this ClaimsPrincipal? user) =>
        Guid.TryParse(user?.FindFirstValue(PlayerIdClaim), out var id) ? new PlayerId(id) : null;

    /// <summary>For code behind authorization, where <see cref="Configure"/> has already checked the claim.</summary>
    public static PlayerId GetPlayerId(this ClaimsPrincipal? user) =>
        user.FindPlayerId() ?? throw new InvalidOperationException("The request has no authenticated player.");

    private static void Configure(JwtBearerOptions options, JwtSettings jwt)
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwt.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            // The same machine signs and validates, so there is no clock difference to forgive.
            ClockSkew = TimeSpan.Zero,
        };
        options.Events = new JwtBearerEvents
        {
            // WebSockets cannot send the Authorization header from every client, so the hub also reads the query.
            OnMessageReceived = context =>
            {
                if (context.Request.Path.StartsWithSegments(GameHub.Route) &&
                    context.Request.Query["access_token"].ToString() is { Length: > 0 } token)
                    context.Token = token;
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                if (context.Principal.FindPlayerId() is null) context.Fail("The token has no valid player ID.");
                return Task.CompletedTask;
            },
        };
    }

    private static bool HasStrongKey(JwtSettings jwt)
    {
        var key = new byte[jwt.SigningKey.Length];
        return Convert.TryFromBase64String(jwt.SigningKey, key, out var length) && length >= MinimumKeyBytes;
    }
}

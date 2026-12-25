using System.Security.Claims;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;
using Runepawn.Server.Host.Auth;

namespace Runepawn.Server.Host.Rest;

/// <summary>The addresses from <see cref="ApiRoutes"/>. They only pass requests to modules.</summary>
internal static class RestApi
{
    public static void MapRestApi(this WebApplication app)
    {
        var api = app.MapGroup("");
        api.AddEndpointFilter(async (context, next) =>
            Errors.FindVersionError(context.Arguments) is { } error ? Errors.ToResponse(error) : await next(context));

        api.MapPost(ApiRoutes.GuestLogin,
            async (GuestLoginRequest request, Module<IIdentityService> identity, CancellationToken cancellationToken) =>
                Respond(await identity.Service.LoginAsGuestAsync(request, cancellationToken))).AllowAnonymous().RequireRateLimiting(LoginLimit.Policy);
        api.MapPost(ApiRoutes.Refresh,
            async (RefreshTokenRequest request, Module<IIdentityService> identity, CancellationToken cancellationToken) =>
                Respond(await identity.Service.RefreshAsync(request, cancellationToken))).AllowAnonymous().RequireRateLimiting(LoginLimit.Policy);
        api.MapPost(ApiRoutes.Logout,
            async (LogoutRequest request, ClaimsPrincipal user, Module<IIdentityService> identity, CancellationToken cancellationToken) =>
                await identity.Service.LogoutAsync(user.GetPlayerId(), request, cancellationToken) is { Error: { } error }
                    ? Errors.ToResponse(error)
                    : Results.NoContent());

        api.MapGet(ApiRoutes.Profile,
            async (ClaimsPrincipal user, Module<IIdentityService> identity, CancellationToken cancellationToken) =>
                Respond(await identity.Service.GetProfileAsync(user.GetPlayerId(), cancellationToken)));
        api.MapPut(ApiRoutes.ProfileName,
            async (ChangeNameRequest request, ClaimsPrincipal user, Module<IIdentityService> identity, CancellationToken cancellationToken) =>
                Respond(await identity.Service.ChangeNameAsync(user.GetPlayerId(), request, cancellationToken)));
        api.MapGet(ApiRoutes.Statistics,
            async (ClaimsPrincipal user, Module<IStatisticsService> statistics, CancellationToken cancellationToken) =>
                Respond(await statistics.Service.GetStatisticsAsync(user.GetPlayerId(), cancellationToken)));

        api.MapGet(ApiRoutes.Catalog,
            (Module<ILoadoutService> loadout, CancellationToken cancellationToken) =>
                loadout.Service.GetCatalogAsync(cancellationToken));
        api.MapGet(ApiRoutes.Collection,
            async (ClaimsPrincipal user, Module<ILoadoutService> loadout, CancellationToken cancellationToken) =>
                Respond(await loadout.Service.GetCollectionAsync(user.GetPlayerId(), cancellationToken)));
        api.MapGet(ApiRoutes.Loadout,
            async (ClaimsPrincipal user, Module<ILoadoutService> loadout, CancellationToken cancellationToken) =>
                Respond(await loadout.Service.GetLoadoutAsync(user.GetPlayerId(), cancellationToken)));
        api.MapPut(ApiRoutes.Loadout,
            async (SaveLoadoutRequest request, ClaimsPrincipal user, Module<ILoadoutService> loadout, CancellationToken cancellationToken) =>
                Respond(await loadout.Service.SaveLoadoutAsync(user.GetPlayerId(), request, cancellationToken)));

        api.MapGet(ApiRoutes.Wallet,
            async (ClaimsPrincipal user, Module<IEconomyService> economy, CancellationToken cancellationToken) =>
                Respond(await economy.Service.GetWalletAsync(user.GetPlayerId(), cancellationToken)));
        api.MapGet(ApiRoutes.Shop,
            async (ClaimsPrincipal user, Module<IEconomyService> economy, CancellationToken cancellationToken) =>
                Respond(await economy.Service.GetShopAsync(user.GetPlayerId(), cancellationToken)));
        api.MapPost(ApiRoutes.BuyPawn,
            async (BuyPawnRequest request, ClaimsPrincipal user, Module<IEconomyService> economy, CancellationToken cancellationToken) =>
                Respond(await economy.Service.BuyPawnAsync(user.GetPlayerId(), request, cancellationToken)));
        api.MapPost(ApiRoutes.BuyCommander,
            async (BuyCommanderRequest request, ClaimsPrincipal user, Module<IEconomyService> economy, CancellationToken cancellationToken) =>
                Respond(await economy.Service.BuyCommanderAsync(user.GetPlayerId(), request, cancellationToken)));
        api.MapPost(ApiRoutes.BuySet,
            async (BuySetRequest request, ClaimsPrincipal user, Module<IEconomyService> economy, CancellationToken cancellationToken) =>
                Respond(await economy.Service.BuySetAsync(user.GetPlayerId(), request, cancellationToken)));
        api.MapPost(ApiRoutes.TakeGift,
            async (TakeGiftRequest request, ClaimsPrincipal user, Module<IEconomyService> economy, CancellationToken cancellationToken) =>
                Respond(await economy.Service.TakeGiftAsync(user.GetPlayerId(), cancellationToken)));

        api.MapGet(ApiRoutes.ActiveMatch,
            (ClaimsPrincipal user, Module<IGameSessionService> matches, CancellationToken cancellationToken) =>
                matches.Service.GetActiveMatchAsync(user.GetPlayerId(), cancellationToken));
        api.MapGet(ApiRoutes.LeavePenalty,
            (ClaimsPrincipal user, Module<IMatchmakingService> matchmaking, CancellationToken cancellationToken) =>
                matchmaking.Service.GetLeavePenaltyAsync(user.GetPlayerId(), cancellationToken));
    }

    private static IResult Respond<T>(Result<T> result) where T : class =>
        result.IsSuccess ? Results.Ok(result.Value) : Errors.ToResponse(result.Error);
}

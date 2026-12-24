using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace Runepawn.Server.Host.Rest;

/// <summary>
/// Behind a proxy every request comes from one address. The proxy adds the address of the player in the X-Forwarded-For header, which
/// anyone else could forge, so it is read only from the proxy named in the settings. Without the setting the header is ignored.
/// </summary>
internal static class TrustedProxy
{
    public const string Setting = "TrustedProxy";

    public static void AddTrustedProxy(this IServiceCollection services, IConfiguration configuration)
    {
        var text = configuration[Setting];
        IPAddress? proxy = null;
        if (!string.IsNullOrWhiteSpace(text) && !IPAddress.TryParse(text, out proxy))
            throw new InvalidOperationException($"{Setting} must be an IP address.");

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            // The defaults trust this machine.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            if (proxy is null) return;
            options.KnownProxies.Add(proxy);
            // Only the last address in the header is used, because a player can send the earlier ones.
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
        });
    }
}

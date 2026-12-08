using Microsoft.AspNetCore.HttpOverrides;

namespace Api.Hosting;

public static class ProxySetup
{
    // Behind Cloudflare + Coolify's Traefik, TLS ends at the proxy and the container receives plain
    // HTTP. Trust the forwarded headers so the app sees the real scheme and client IP. The container is
    // only reachable through Traefik on the Docker network, so any proxy address is accepted.
    // The client IP comes from Cloudflare's CF-Connecting-IP: X-Forwarded-For's last hop is Cloudflare's
    // edge, which would put every user of one edge location in the same rate-limit bucket. A client can
    // set CF-Connecting-IP itself only if the server also accepts traffic that bypasses Cloudflare.
    public static IServiceCollection AddProxyForwarding(this IServiceCollection services) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardedForHeaderName = "CF-Connecting-IP";
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
}

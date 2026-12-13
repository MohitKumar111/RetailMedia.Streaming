using System.Security.Claims;
using RetailMedia.Infrastructure.Governance;

namespace RetailMedia.Insights.Api.Routing;

/// <summary>Small helpers shared by every GET endpoint in the insights API.</summary>
internal static class InsightsRouteHelpers
{
    /// <summary>
    /// Normalizes a (from, to) query window to UTC. Defaults to the last 24 hours and
    /// swaps the two bounds if the caller passes them in the wrong order.
    /// </summary>
    public static (DateTimeOffset From, DateTimeOffset To) NormalizeRange(
        DateTimeOffset? from, DateTimeOffset? to)
    {
        var toUtc = (to ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var fromUtc = (from ?? toUtc.AddHours(-24)).ToUniversalTime();
        if (fromUtc > toUtc) (fromUtc, toUtc) = (toUtc, fromUtc);
        return (fromUtc, toUtc);
    }

    /// <summary>
    /// Returns <c>null</c> when the caller may view the campaign; otherwise returns the
    /// <see cref="IResult"/> the endpoint should short-circuit with (401 or 403).
    /// </summary>
    public static async Task<IResult?> EnsureViewerAsync(
        HttpContext http,
        string campaignId,
        IFgaAuthorizer fga,
        CancellationToken ct)
    {
        var sub = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(sub))
            return Results.Unauthorized();

        var allowed = await fga.CheckAsync(sub, "viewer", $"campaign:{campaignId}", ct);
        return allowed ? null : Results.Forbid();
    }

    /// <summary>Returns the tenant id taken from the <c>X-Tenant-Id</c> header.</summary>
    public static string ResolveTenant(HttpContext http) =>
        http.Request.Headers["X-Tenant-Id"].FirstOrDefault() ?? "unknown";
}

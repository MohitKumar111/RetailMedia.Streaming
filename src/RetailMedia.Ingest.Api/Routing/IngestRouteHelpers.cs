using System.Security.Claims;
using RetailMedia.Infrastructure.Governance;

namespace RetailMedia.Ingest.Api.Routing;

/// <summary>Small helpers shared by every POST endpoint in the ingest API.</summary>
internal static class IngestRouteHelpers
{
    /// <summary>Prefers the <c>X-Tenant-Id</c> header; falls back to the body-supplied tenant.</summary>
    public static string ResolveTenant(HttpContext http, string fallback)
    {
        var header = http.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(header) ? header! : fallback;
    }

    /// <summary>
    /// Returns <c>null</c> when the caller may publish to the campaign; otherwise returns the
    /// <see cref="IResult"/> the endpoint should short-circuit with (401 or 403).
    /// </summary>
    public static async Task<IResult?> EnsurePublisherAsync(
        HttpContext http,
        string campaignId,
        IFgaAuthorizer fga,
        CancellationToken ct)
    {
        var sub = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(sub))
            return Results.Unauthorized();

        var allowed = await fga.CheckAsync(sub, "publisher", $"campaign:{campaignId}", ct);
        return allowed ? null : Results.Forbid();
    }
}

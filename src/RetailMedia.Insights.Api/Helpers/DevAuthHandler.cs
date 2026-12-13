// --------------------------------------------------------------------------------------
// DevAuthHandler
// --------------------------------------------------------------------------------------
// Dev/demo-only AuthenticationHandler that signs every request in as a fixed principal,
// so [Authorize] and EnsureViewerAsync are satisfied without a real Auth0 JWT. Wired up
// only when the host runs under ASPNETCORE_ENVIRONMENT=Development.
// --------------------------------------------------------------------------------------
#nullable enable

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RetailMedia.Insights.Api.Helpers;

/// <summary>
/// Minimal <see cref="AuthenticationHandler{TOptions}"/> that auto-authenticates every
/// request as a fixed "dev-user" principal, carrying the <see cref="ClaimTypes.NameIdentifier"/>
/// claim that <c>InsightsRouteHelpers.EnsureViewerAsync</c> reads. Dev/demo only — it
/// performs no credential validation whatsoever.
/// </summary>
internal sealed class DevAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Dev";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Issue a ticket for a fixed principal so downstream [Authorize] passes and
        // EnsureViewerAsync finds a non-empty sub claim to feed into the FGA stub.
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "dev-user"),
            new Claim(ClaimTypes.Name, "dev-user"),
        }, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

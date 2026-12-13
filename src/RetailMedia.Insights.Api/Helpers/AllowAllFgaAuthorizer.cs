// --------------------------------------------------------------------------------------
// AllowAllFgaAuthorizer
// --------------------------------------------------------------------------------------
// Dev/demo-only replacement for the HTTP-backed Auth0 FGA authorizer. Grants every
// relation check so the FGA code path can run locally without a provisioned FGA store.
// Wired up only when the host runs under ASPNETCORE_ENVIRONMENT=Development.
// --------------------------------------------------------------------------------------
#nullable enable

using RetailMedia.Infrastructure.Governance;

namespace RetailMedia.Insights.Api.Helpers;

/// <summary>
/// Dev/demo <see cref="IFgaAuthorizer"/> that unconditionally grants every relation
/// check. Lets the GET endpoints exercise the FGA code path without a provisioned
/// Auth0 FGA store, while production still runs the real Auth0FgaAuthorizer.
/// </summary>
internal sealed class AllowAllFgaAuthorizer : IFgaAuthorizer
{
    public Task<bool> CheckAsync(string userSub, string relation, string objectRef, CancellationToken ct)
        => Task.FromResult(true);
}

namespace RetailMedia.Infrastructure.Governance;

/// <summary>Wire shape of an Auth0 FGA <c>/check</c> response.</summary>
/// <param name="Allowed">True when FGA grants the requested relation.</param>
internal sealed record FgaCheckResponse(bool Allowed);

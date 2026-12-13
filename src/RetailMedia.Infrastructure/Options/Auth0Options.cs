namespace RetailMedia.Infrastructure.Options;

/// <summary>Auth0 (OAuth 2.0 / OIDC + FGA) configuration bound from the <c>Auth0</c> section.</summary>
public sealed class Auth0Options
{
    /// <summary>Auth0 tenant domain used as the JWT issuer.</summary>
    public string Domain { get; set; } = default!;

    /// <summary>Expected JWT audience claim (per API).</summary>
    public string Audience { get; set; } = default!;

    /// <summary>Base URL of the Auth0 FGA API used for ReBAC checks.</summary>
    public string FgaApiUrl { get; set; } = default!;

    /// <summary>Auth0 FGA store identifier.</summary>
    public string FgaStoreId { get; set; } = default!;
}

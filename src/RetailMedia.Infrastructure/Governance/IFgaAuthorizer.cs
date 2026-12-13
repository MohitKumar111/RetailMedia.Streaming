namespace RetailMedia.Infrastructure.Governance;

/// <summary>
/// Fine-grained authorization check against Auth0 FGA (ReBAC). A <c>true</c> result means
/// <paramref name="userSub"/> has <paramref name="relation"/> on <paramref name="objectRef"/>.
/// </summary>
public interface IFgaAuthorizer
{
    /// <summary>Returns true when the FGA store grants the requested relation.</summary>
    /// <param name="userSub">JWT <c>sub</c> claim of the caller.</param>
    /// <param name="relation">Relation label (e.g. <c>viewer</c>, <c>publisher</c>, <c>admin</c>).</param>
    /// <param name="objectRef">Object identifier in <c>type:id</c> form (e.g. <c>campaign:42</c>).</param>
    Task<bool> CheckAsync(string userSub, string relation, string objectRef, CancellationToken ct);
}

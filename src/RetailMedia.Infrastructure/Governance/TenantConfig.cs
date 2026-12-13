namespace RetailMedia.Infrastructure.Governance;

/// <summary>Per-tenant quota and SLA settings persisted in Cloud Firestore.</summary>
/// <param name="TenantId">Unique retailer identifier.</param>
/// <param name="RequestsPerSecondQuota">Soft RPS quota enforced at Apigee + API layer.</param>
/// <param name="SlaTier">SLA tier label (e.g. <c>standard</c>, <c>premium</c>).</param>
/// <param name="IsWhale">True when the tenant warrants a dedicated Pub/Sub topic to avoid noisy-neighbor effects.</param>
public sealed record TenantConfig(
    string TenantId,
    int RequestsPerSecondQuota,
    string SlaTier,
    bool IsWhale);

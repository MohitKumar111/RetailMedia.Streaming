namespace RetailMedia.Infrastructure.Governance;

/// <summary>Reads tenant quotas and SLA tiers from the configured backing store.</summary>
public interface ITenantConfigStore
{
    /// <summary>Returns the tenant config, or <c>null</c> when none exists.</summary>
    Task<TenantConfig?> GetAsync(string tenantId, CancellationToken ct);
}

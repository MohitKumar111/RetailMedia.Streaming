using Google.Cloud.Firestore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RetailMedia.Infrastructure.Options;

namespace RetailMedia.Infrastructure.Governance;

/// <summary>Cloud Firestore implementation of <see cref="ITenantConfigStore"/>.</summary>
public sealed class FirestoreTenantConfigStore(
    IOptions<FirestoreOptions> options,
    ILogger<FirestoreTenantConfigStore> logger) : ITenantConfigStore
{
    private readonly FirestoreOptions _opts = options.Value;
    private FirestoreDb? _db;

    /// <inheritdoc />
    public async Task<TenantConfig?> GetAsync(string tenantId, CancellationToken ct)
    {
        _db ??= await FirestoreDb.CreateAsync(_opts.ProjectId);

        var snapshot = await _db
            .Collection(_opts.TenantsCollection)
            .Document(tenantId)
            .GetSnapshotAsync(ct);

        if (!snapshot.Exists)
        {
            logger.LogWarning("Tenant config not found for {TenantId}", tenantId);
            return null;
        }

        return new TenantConfig(
            TenantId: tenantId,
            RequestsPerSecondQuota: snapshot.GetValue<int?>("rps_quota") ?? 1000,
            SlaTier: snapshot.GetValue<string?>("sla_tier") ?? "standard",
            IsWhale: snapshot.GetValue<bool?>("is_whale") ?? false);
    }
}

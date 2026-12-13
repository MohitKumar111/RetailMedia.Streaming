namespace RetailMedia.Infrastructure.Options;

/// <summary>Cloud Firestore configuration bound from the <c>Firestore</c> section.</summary>
public sealed class FirestoreOptions
{
    /// <summary>GCP project that hosts the Firestore database.</summary>
    public string ProjectId { get; set; } = default!;

    /// <summary>Collection that stores per-tenant quotas and SLA tiers.</summary>
    public string TenantsCollection { get; set; } = "tenant_configs";
}

namespace RetailMedia.Infrastructure.Options;

/// <summary>ClickHouse Cloud configuration bound from the <c>ClickHouse</c> section.</summary>
public sealed class ClickHouseOptions
{
    /// <summary>Full ADO-style connection string; secrets must come from a secret store.</summary>
    public string ConnectionString { get; set; } = default!;

    /// <summary>Database that owns the campaign metrics tables.</summary>
    public string Database { get; set; } = "retail_media";

    /// <summary>Region hosting the cluster — kept in sync with the GKE region for low latency.</summary>
    public string Region { get; set; } = "europe-west2";
}

namespace RetailMedia.Contracts.Insights;

/// <summary>Payload returned by <c>GET /ad/{campaignId}/clicks</c>.</summary>
public sealed record CampaignClicksResponse(
    string CampaignId,
    string TenantId,
    DateTimeOffset From,
    DateTimeOffset To,
    long TotalClicks,
    IReadOnlyList<CampaignMetricPoint> Series);

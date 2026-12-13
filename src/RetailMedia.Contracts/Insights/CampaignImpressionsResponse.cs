namespace RetailMedia.Contracts.Insights;

/// <summary>Payload returned by <c>GET /ad/{campaignId}/impressions</c>.</summary>
public sealed record CampaignImpressionsResponse(
    string CampaignId,
    string TenantId,
    DateTimeOffset From,
    DateTimeOffset To,
    long TotalImpressions,
    IReadOnlyList<CampaignMetricPoint> Series);

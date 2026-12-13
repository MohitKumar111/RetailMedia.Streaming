namespace RetailMedia.Contracts.Insights;

/// <summary>
/// Payload returned by <c>GET /ad/{campaignId}/clickToBasket</c> — exposes the attribution
/// rate (basket adds / clicks) alongside the underlying totals and time series.
/// </summary>
public sealed record CampaignClickToBasketResponse(
    string CampaignId,
    string TenantId,
    DateTimeOffset From,
    DateTimeOffset To,
    long TotalClicks,
    long TotalBasketAdds,
    double ClickToBasketRate,
    IReadOnlyList<CampaignMetricPoint> Series);

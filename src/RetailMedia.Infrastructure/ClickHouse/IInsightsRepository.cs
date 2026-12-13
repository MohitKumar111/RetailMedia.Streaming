using RetailMedia.Contracts.Insights;

namespace RetailMedia.Infrastructure.ClickHouse;

/// <summary>Read-plane abstraction over the hourly campaign-metrics rollup in ClickHouse Cloud.</summary>
public interface IInsightsRepository
{
    /// <summary>Returns total clicks and an hourly time series for a campaign.</summary>
    Task<CampaignClicksResponse> GetClicksAsync(
        string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct);

    /// <summary>Returns total impressions and an hourly time series for a campaign.</summary>
    Task<CampaignImpressionsResponse> GetImpressionsAsync(
        string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct);

    /// <summary>Returns the click-to-basket attribution rate for a campaign window.</summary>
    Task<CampaignClickToBasketResponse> GetClickToBasketAsync(
        string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
}

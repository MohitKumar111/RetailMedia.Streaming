// --------------------------------------------------------------------------------------
// InMemoryInsightsRepository
// --------------------------------------------------------------------------------------
// Dev/demo-only replacement for the ClickHouse-backed IInsightsRepository. Fabricates a
// deterministic hourly rollup for any (tenant, campaign, window) so the GET endpoints
// can be exercised without any external services. Wired up only when the host runs
// under ASPNETCORE_ENVIRONMENT=Development.
// --------------------------------------------------------------------------------------
#nullable enable

using RetailMedia.Contracts.Insights;
using RetailMedia.Infrastructure.ClickHouse;

namespace RetailMedia.Insights.Api.Helpers;

/// <summary>
/// In-memory <see cref="IInsightsRepository"/> that fabricates a deterministic hourly
/// rollup for any (tenant, campaign, window) triple. Shapes match what the real
/// ClickHouse-backed repository would return, so downstream code and API responses
/// look identical to callers.
/// </summary>
internal sealed class InMemoryInsightsRepository : IInsightsRepository
{
    public Task<CampaignClicksResponse> GetClicksAsync(
        string tenantId, string campaignId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        // Clicks typically sit in the low-tens-per-hour range for a mid-sized campaign.
        var series = BuildSeries(campaignId, from, to, baseline: 50, amplitude: 40);
        var total = series.Sum(p => p.Count);
        return Task.FromResult(new CampaignClicksResponse(campaignId, tenantId, from, to, total, series));
    }

    public Task<CampaignImpressionsResponse> GetImpressionsAsync(
        string tenantId, string campaignId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        // Impressions outnumber clicks by roughly an order of magnitude.
        var series = BuildSeries(campaignId, from, to, baseline: 800, amplitude: 300);
        var total = series.Sum(p => p.Count);
        return Task.FromResult(new CampaignImpressionsResponse(campaignId, tenantId, from, to, total, series));
    }

    public Task<CampaignClickToBasketResponse> GetClickToBasketAsync(
        string tenantId, string campaignId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        // Build the two underlying series independently so the derived click-to-basket
        // rate looks plausible (~10-20%) rather than a fixed ratio.
        var clicks = BuildSeries(campaignId, from, to, baseline: 50, amplitude: 40);
        var baskets = BuildSeries(campaignId, from, to, baseline: 8, amplitude: 6);
        var totalClicks = clicks.Sum(p => p.Count);
        var totalBaskets = baskets.Sum(p => p.Count);
        var rate = totalClicks == 0 ? 0 : (double)totalBaskets / totalClicks;
        return Task.FromResult(new CampaignClickToBasketResponse(
            campaignId, tenantId, from, to, totalClicks, totalBaskets, rate, baskets));
    }

    /// <summary>
    /// Emits one <see cref="CampaignMetricPoint"/> per hour between <paramref name="from"/>
    /// and <paramref name="to"/>. The count is a deterministic function of (campaign, bucket)
    /// so repeated calls with the same window return identical data — handy when poking
    /// the endpoints by hand or writing smoke tests.
    /// </summary>
    private static List<CampaignMetricPoint> BuildSeries(
        string campaignId, DateTimeOffset from, DateTimeOffset to, long baseline, long amplitude)
    {
        var points = new List<CampaignMetricPoint>();
        // Snap the start of the window to the beginning of its hour, matching the real
        // SummingMergeTree rollup's bucketing semantics.
        var start = new DateTimeOffset(from.UtcDateTime.Date.AddHours(from.UtcDateTime.Hour), TimeSpan.Zero);
        var seed = campaignId.GetHashCode();
        for (var bucket = start; bucket < to; bucket = bucket.AddHours(1))
        {
            // Hash (campaign, hour) → signed noise in [-amplitude, +amplitude], added to the
            // baseline. Not cryptographic — just varies the series enough to look realistic.
            var hash = HashCode.Combine(seed, bucket.UtcTicks);
            var noise = (Math.Abs(hash) % (amplitude * 2 + 1)) - amplitude;
            points.Add(new CampaignMetricPoint(bucket, Math.Max(0, baseline + noise)));
        }
        return points;
    }
}

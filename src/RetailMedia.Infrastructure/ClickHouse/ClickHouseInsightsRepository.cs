using ClickHouse.Client.ADO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RetailMedia.Contracts.Insights;
using RetailMedia.Infrastructure.Options;

namespace RetailMedia.Infrastructure.ClickHouse;

/// <summary>
/// ClickHouse implementation of <see cref="IInsightsRepository"/>. Reads the pre-aggregated
/// hourly rollup maintained by a <c>SummingMergeTree</c> + materialized view so GET APIs stay
/// sub-second even over billions of raw events.
/// </summary>
public sealed class ClickHouseInsightsRepository(
    IOptions<ClickHouseOptions> options,
    ILogger<ClickHouseInsightsRepository> logger) : IInsightsRepository
{
    private readonly ClickHouseOptions _opts = options.Value;

    /// <inheritdoc />
    public async Task<CampaignClicksResponse> GetClicksAsync(
        string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var sql = $@"
            SELECT toStartOfHour(event_time) AS bucket, sum(clicks) AS c
            FROM {_opts.Database}.campaign_metrics_hourly
            WHERE tenant_id = {{tenant:String}}
              AND campaign_id = {{campaign:String}}
              AND event_time >= {{from:DateTime64(3)}}
              AND event_time <  {{to:DateTime64(3)}}
            GROUP BY bucket ORDER BY bucket";

        var series = await QuerySeriesAsync(sql, tenantId, campaignId, from, to, ct);
        var total = series.Sum(p => p.Count);
        return new CampaignClicksResponse(campaignId, tenantId, from, to, total, series);
    }

    /// <inheritdoc />
    public async Task<CampaignImpressionsResponse> GetImpressionsAsync(
        string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var sql = $@"
            SELECT toStartOfHour(event_time) AS bucket, sum(impressions) AS c
            FROM {_opts.Database}.campaign_metrics_hourly
            WHERE tenant_id = {{tenant:String}}
              AND campaign_id = {{campaign:String}}
              AND event_time >= {{from:DateTime64(3)}}
              AND event_time <  {{to:DateTime64(3)}}
            GROUP BY bucket ORDER BY bucket";

        var series = await QuerySeriesAsync(sql, tenantId, campaignId, from, to, ct);
        var total = series.Sum(p => p.Count);
        return new CampaignImpressionsResponse(campaignId, tenantId, from, to, total, series);
    }

    /// <inheritdoc />
    public async Task<CampaignClickToBasketResponse> GetClickToBasketAsync(
        string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var sql = $@"
            SELECT toStartOfHour(event_time) AS bucket,
                   sum(clicks)      AS clicks,
                   sum(basket_adds) AS basket_adds
            FROM {_opts.Database}.campaign_metrics_hourly
            WHERE tenant_id = {{tenant:String}}
              AND campaign_id = {{campaign:String}}
              AND event_time >= {{from:DateTime64(3)}}
              AND event_time <  {{to:DateTime64(3)}}
            GROUP BY bucket ORDER BY bucket";

        await using var connection = new ClickHouseConnection(_opts.ConnectionString);
        await connection.OpenAsync(ct);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        BindRangeParameters(cmd, tenantId, campaignId, from, to);

        var series = new List<CampaignMetricPoint>();
        long totalClicks = 0, totalBaskets = 0;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var bucket = new DateTimeOffset(reader.GetDateTime(0), TimeSpan.Zero);
            var clicks = Convert.ToInt64(reader.GetValue(1));
            var baskets = Convert.ToInt64(reader.GetValue(2));
            totalClicks += clicks;
            totalBaskets += baskets;
            series.Add(new CampaignMetricPoint(bucket, baskets));
        }

        var rate = totalClicks == 0 ? 0 : (double)totalBaskets / totalClicks;
        return new CampaignClickToBasketResponse(
            campaignId, tenantId, from, to, totalClicks, totalBaskets, rate, series);
    }

    /// <summary>Runs a two-column (bucket, count) query and materializes the series.</summary>
    private async Task<IReadOnlyList<CampaignMetricPoint>> QuerySeriesAsync(
        string sql, string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        await using var connection = new ClickHouseConnection(_opts.ConnectionString);
        await connection.OpenAsync(ct);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        BindRangeParameters(cmd, tenantId, campaignId, from, to);

        var points = new List<CampaignMetricPoint>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var bucket = new DateTimeOffset(reader.GetDateTime(0), TimeSpan.Zero);
            var count = Convert.ToInt64(reader.GetValue(1));
            points.Add(new CampaignMetricPoint(bucket, count));
        }

        logger.LogDebug("ClickHouse returned {Count} points for {Tenant}/{Campaign}",
            points.Count, tenantId, campaignId);
        return points;
    }

    /// <summary>Binds the four parameters that every query in this repository shares.</summary>
    private static void BindRangeParameters(
        System.Data.Common.DbCommand cmd,
        string tenantId, string campaignId,
        DateTimeOffset from, DateTimeOffset to)
    {
        cmd.AddParameter("tenant", "String", tenantId);
        cmd.AddParameter("campaign", "String", campaignId);
        cmd.AddParameter("from", "DateTime64(3)", from.UtcDateTime);
        cmd.AddParameter("to", "DateTime64(3)", to.UtcDateTime);
    }
}

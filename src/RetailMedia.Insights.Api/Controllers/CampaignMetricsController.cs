// --------------------------------------------------------------------------------------
// CampaignMetricsController
// --------------------------------------------------------------------------------------
// Read-plane GET endpoints that serve pre-aggregated campaign metrics to dashboards.
// Each action follows the same pipeline:
//   1. [Authorize] enforces an authenticated caller (JwtBearer in prod, DevAuthHandler
//      in Development).
//   2. EnsureViewerAsync asks Auth0 FGA (or the stub) whether this caller has the
//      campaign:{id}#viewer relation.
//   3. The response is memoized for a few seconds to absorb dashboard refresh bursts;
//      on a cache miss the IInsightsRepository reads the SummingMergeTree rollup.
// --------------------------------------------------------------------------------------
#nullable enable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using RetailMedia.Contracts.Insights;
using RetailMedia.Infrastructure.ClickHouse;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Insights.Api.ModelBinders;
using RetailMedia.Insights.Api.Routing;

namespace RetailMedia.Insights.Api.Controllers;

[ApiController]
[Authorize]
[Route("ad/{campaignId}")]
public sealed class CampaignMetricsController(
    IInsightsRepository repository,
    IFgaAuthorizer fga,
    IMemoryCache cache) : ControllerBase
{
    // Short TTL that matches Apigee's edge cache — safe for dashboard refresh bursts.
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(5);

    [HttpGet("clicks")]
    [ProducesResponseType(typeof(CampaignClicksResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IResult> GetClicks(
        string campaignId,
        [FromQuery, ModelBinder(typeof(IsoDateTimeModelBinder))] DateTime? from,
        [FromQuery, ModelBinder(typeof(IsoDateTimeModelBinder))] DateTime? to,
        CancellationToken ct) =>
        ServeAsync(
            campaignId, from, to, "clicks",
            (tenant, fromUtc, toUtc, token) =>
                repository.GetClicksAsync(tenant, campaignId, fromUtc, toUtc, token),
            ct);

    [HttpGet("impressions")]
    [ProducesResponseType(typeof(CampaignImpressionsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IResult> GetImpressions(
        string campaignId,
        [FromQuery, ModelBinder(typeof(IsoDateTimeModelBinder))] DateTime? from,
        [FromQuery, ModelBinder(typeof(IsoDateTimeModelBinder))] DateTime? to,
        CancellationToken ct) =>
        ServeAsync(
            campaignId, from, to, "impr",
            (tenant, fromUtc, toUtc, token) =>
                repository.GetImpressionsAsync(tenant, campaignId, fromUtc, toUtc, token),
            ct);

    [HttpGet("clickToBasket")]
    [ProducesResponseType(typeof(CampaignClickToBasketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IResult> GetClickToBasket(
        string campaignId,
        [FromQuery, ModelBinder(typeof(IsoDateTimeModelBinder))] DateTime? from,
        [FromQuery, ModelBinder(typeof(IsoDateTimeModelBinder))] DateTime? to,
        CancellationToken ct) =>
        ServeAsync(
            campaignId, from, to, "c2b",
            (tenant, fromUtc, toUtc, token) =>
                repository.GetClickToBasketAsync(tenant, campaignId, fromUtc, toUtc, token),
            ct);

    /// <summary>
    /// Shared request pipeline for every metric endpoint: FGA viewer check, UTC range
    /// normalization, per-(tenant, campaign, window) response caching, then delegation
    /// to the supplied repository fetch.
    /// </summary>
    /// <remarks>
    /// <paramref name="from"/> and <paramref name="to"/> are bound as <see cref="DateTime"/>
    /// via <see cref="IsoDateTimeModelBinder"/>, which tolerates the "+"→space query-string
    /// corruption. Values arrive already adjusted to UTC; the wrap to <see cref="DateTimeOffset"/>
    /// is just to feed the existing <see cref="InsightsRouteHelpers.NormalizeRange"/> helper.
    /// </remarks>
    private async Task<IResult> ServeAsync<TResponse>(
        string campaignId,
        DateTime? from,
        DateTime? to,
        string cachePrefix,
        Func<string, DateTimeOffset, DateTimeOffset, CancellationToken, Task<TResponse>> fetch,
        CancellationToken ct)
    {
        var denied = await InsightsRouteHelpers.EnsureViewerAsync(HttpContext, campaignId, fga, ct);
        if (denied is not null) return denied;

        var (fromUtc, toUtc) = InsightsRouteHelpers.NormalizeRange(ToOffset(from), ToOffset(to));
        var tenant = InsightsRouteHelpers.ResolveTenant(HttpContext);
        var key = $"{cachePrefix}:{tenant}:{campaignId}:{fromUtc:O}:{toUtc:O}";

        var payload = await cache.GetOrCreateAsync(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheTtl;
            return fetch(tenant, fromUtc, toUtc, ct);
        });
        return Results.Ok(payload);
    }

    private static DateTimeOffset? ToOffset(DateTime? value) =>
        value is null ? null : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));
}

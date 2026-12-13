// --------------------------------------------------------------------------------------
// AdEventsController
// --------------------------------------------------------------------------------------
// Write-plane POST endpoints that accept ad-engagement events (impressions, clicks,
// click-to-basket) from first-party storefronts and relay them to Pub/Sub. Each action
// follows the same pipeline:
//   1. [Authorize] enforces an authenticated caller (JwtBearer Auth0 OIDC).
//   2. EnsurePublisherAsync asks Auth0 FGA (ReBAC) whether this caller has the
//      campaign:{id}#publisher relation.
//   3. The event is normalized (campaign + tenant stamped from URL/header) and
//      published to a tenant-segregated Pub/Sub topic.
//   4. 202 Accepted is returned with the event id so callers can reconcile idempotently.
// --------------------------------------------------------------------------------------
#nullable enable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RetailMedia.Contracts.Events;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Infrastructure.PubSub;
using RetailMedia.Ingest.Api.Routing;

namespace RetailMedia.Ingest.Api.Controllers;

[ApiController]
[Authorize]
[Route("ad/{campaignId}")]
public sealed class AdEventsController(
    IEventPublisher publisher,
    IFgaAuthorizer fga,
    ILogger<AdEventsController> logger) : ControllerBase
{
    [HttpPost("impressions")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IResult> PostImpression(
        string campaignId,
        [FromBody] ImpressionEvent evt,
        CancellationToken ct) =>
        AcceptAsync(campaignId, evt, "impressions", "Impression accepted {EventId}", ct);

    [HttpPost("clicks")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IResult> PostClick(
        string campaignId,
        [FromBody] ClickEvent evt,
        CancellationToken ct) =>
        AcceptAsync(campaignId, evt, "clicks", "Click accepted {EventId}", ct);

    [HttpPost("clickToBasket")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IResult> PostClickToBasket(
        string campaignId,
        [FromBody] ClickToBasketEvent evt,
        CancellationToken ct)
    {
        var denied = await IngestRouteHelpers.EnsurePublisherAsync(HttpContext, campaignId, fga, ct);
        if (denied is not null) return denied;

        evt = evt with
        {
            CampaignId = campaignId,
            TenantId = IngestRouteHelpers.ResolveTenant(HttpContext, evt.TenantId)
        };
        await publisher.PublishAsync(evt, ct);

        // Extra log detail: the originating click id is the attribution join key.
        logger.LogInformation("ClickToBasket accepted {EventId} (origin click {ClickEventId})",
            evt.EventId, evt.ClickEventId);
        return Results.Accepted($"/ad/{campaignId}/clickToBasket/{evt.EventId}", new { evt.EventId });
    }

    /// <summary>
    /// Shared request pipeline for impressions and clicks: FGA publisher check,
    /// normalize campaign + tenant, publish to Pub/Sub, log, return 202 Accepted.
    /// </summary>
    private async Task<IResult> AcceptAsync<TEvent>(
        string campaignId,
        TEvent evt,
        string segment,
        string logMessageTemplate,
        CancellationToken ct)
        where TEvent : AdEventBase
    {
        var denied = await IngestRouteHelpers.EnsurePublisherAsync(HttpContext, campaignId, fga, ct);
        if (denied is not null) return denied;

        // Trust the URL over the body for the campaign id, and prefer X-Tenant-Id over
        // whatever the client put in the payload — both prevent cross-tenant spoofing.
        // Records' virtual Clone method preserves the concrete runtime type, so the
        // with-expression on TEvent returns TEvent.
        evt = (TEvent)(evt with
        {
            CampaignId = campaignId,
            TenantId = IngestRouteHelpers.ResolveTenant(HttpContext, evt.TenantId)
        });

        await publisher.PublishAsync(evt, ct);
        logger.LogInformation(logMessageTemplate, evt.EventId);
        return Results.Accepted($"/ad/{campaignId}/{segment}/{evt.EventId}", new { evt.EventId });
    }
}

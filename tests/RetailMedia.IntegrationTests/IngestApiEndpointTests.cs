using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using NSubstitute;
using RetailMedia.Contracts.Events;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Infrastructure.PubSub;
using RetailMedia.IntegrationTests.Support;
using Xunit;

namespace RetailMedia.IntegrationTests;

/// <summary>End-to-end tests for the write-plane endpoints exposed by <c>RetailMedia.Ingest.Api</c>.</summary>
public class IngestApiEndpointTests : IClassFixture<IngestApiFactory>
{
    private readonly IngestApiFactory _factory;

    public IngestApiEndpointTests(IngestApiFactory factory)
    {
        _factory = factory;
        _factory.Publisher.ClearReceivedCalls();
        _factory.Fga.ClearReceivedCalls();
    }

    [Fact]
    public async Task Health_IsOpenToAnonymousCallers()
    {
        var client = _factory.CreateClient();

        var resp = await client.GetAsync("/health");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PostClick_PublishesToPubSub_When_FgaAllows()
    {
        _factory.Fga
            .CheckAsync("user-test", "publisher", "campaign:camp-42", Arg.Any<CancellationToken>())
            .Returns(true);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "retailerA");

        var payload = new ClickEvent
        {
            TenantId = "retailerA",
            CampaignId = "ignored-overridden-by-route",
            UserId = "shopper-1",
            PlacementId = "home-hero"
        };

        var resp = await client.PostAsJsonAsync("/ad/camp-42/clicks", payload);

        resp.StatusCode.Should().Be(HttpStatusCode.Accepted);
        await _factory.Publisher.Received(1).PublishAsync(
            Arg.Is<ClickEvent>(e => e.CampaignId == "camp-42" && e.TenantId == "retailerA"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostImpression_Returns403_When_FgaDenies()
    {
        _factory.Fga
            .CheckAsync(Arg.Any<string>(), "publisher", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "retailerA");

        var resp = await client.PostAsJsonAsync("/ad/camp-1/impressions", new ImpressionEvent
        {
            TenantId = "retailerA", CampaignId = "camp-1", UserId = "u-1"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await _factory.Publisher.DidNotReceive().PublishAsync(
            Arg.Any<ImpressionEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostClickToBasket_PublishesEventAndKeepsAttributionLink()
    {
        var clickId = Guid.NewGuid();
        _factory.Fga
            .CheckAsync("user-test", "publisher", "campaign:camp-9", Arg.Any<CancellationToken>())
            .Returns(true);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "retailerB");

        var resp = await client.PostAsJsonAsync("/ad/camp-9/clickToBasket", new ClickToBasketEvent
        {
            TenantId = "retailerB",
            CampaignId = "camp-9",
            UserId = "u-9",
            ClickEventId = clickId,
            Quantity = 3,
            UnitPrice = 12.50m,
            CurrencyCode = "GBP"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Accepted);
        await _factory.Publisher.Received(1).PublishAsync(
            Arg.Is<ClickToBasketEvent>(e =>
                e.CampaignId == "camp-9" &&
                e.TenantId == "retailerB" &&
                e.ClickEventId == clickId &&
                e.Quantity == 3),
            Arg.Any<CancellationToken>());
    }
}

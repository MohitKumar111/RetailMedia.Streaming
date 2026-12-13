using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using NSubstitute;
using RetailMedia.Contracts.Insights;
using RetailMedia.Infrastructure.ClickHouse;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.IntegrationTests.Support;
using Xunit;

namespace RetailMedia.IntegrationTests;

/// <summary>End-to-end tests for the read-plane endpoints exposed by <c>RetailMedia.Insights.Api</c>.</summary>
public class InsightsApiEndpointTests : IClassFixture<InsightsApiFactory>
{
    private readonly InsightsApiFactory _factory;

    public InsightsApiEndpointTests(InsightsApiFactory factory)
    {
        _factory = factory;
        _factory.Repository.ClearReceivedCalls();
        _factory.Fga.ClearReceivedCalls();
    }

    [Fact]
    public async Task GetClicks_Returns200_And_AggregatesFromRepository()
    {
        _factory.Fga
            .CheckAsync("user-test", "viewer", "campaign:camp-1", Arg.Any<CancellationToken>())
            .Returns(true);

        _factory.Repository
            .GetClicksAsync("retailerA", "camp-1",
                Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(ci => new CampaignClicksResponse(
                CampaignId: "camp-1",
                TenantId: "retailerA",
                From: ci.ArgAt<DateTimeOffset>(2),
                To: ci.ArgAt<DateTimeOffset>(3),
                TotalClicks: 2500,
                Series: new[]
                {
                    new CampaignMetricPoint(DateTimeOffset.UtcNow.AddHours(-2), 1000),
                    new CampaignMetricPoint(DateTimeOffset.UtcNow.AddHours(-1), 1500)
                }));

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "retailerA");

        var payload = await client.GetFromJsonAsync<CampaignClicksResponse>("/ad/camp-1/clicks");

        payload!.TotalClicks.Should().Be(2500);
        payload.Series.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetImpressions_Returns403_When_FgaDenies()
    {
        _factory.Fga
            .CheckAsync(Arg.Any<string>(), "viewer", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "retailerA");

        var resp = await client.GetAsync("/ad/camp-1/impressions");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await _factory.Repository.DidNotReceive().GetImpressionsAsync(
            Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetClickToBasket_ReturnsRate_ComputedByRepository()
    {
        _factory.Fga
            .CheckAsync("user-test", "viewer", "campaign:camp-7", Arg.Any<CancellationToken>())
            .Returns(true);

        _factory.Repository
            .GetClickToBasketAsync("retailerB", "camp-7",
                Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(ci => new CampaignClickToBasketResponse(
                CampaignId: "camp-7",
                TenantId: "retailerB",
                From: ci.ArgAt<DateTimeOffset>(2),
                To: ci.ArgAt<DateTimeOffset>(3),
                TotalClicks: 1000,
                TotalBasketAdds: 240,
                ClickToBasketRate: 0.24,
                Series: Array.Empty<CampaignMetricPoint>()));

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "retailerB");

        var payload = await client.GetFromJsonAsync<CampaignClickToBasketResponse>("/ad/camp-7/clickToBasket");

        payload!.TotalBasketAdds.Should().Be(240);
        payload.ClickToBasketRate.Should().BeApproximately(0.24, 1e-9);
    }

    [Fact]
    public async Task GetClicks_UsesInMemoryCache_OnRepeatedCalls()
    {
        _factory.Fga
            .CheckAsync("user-test", "viewer", "campaign:camp-cache", Arg.Any<CancellationToken>())
            .Returns(true);

        _factory.Repository
            .GetClicksAsync("retailerC", "camp-cache",
                Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(ci => new CampaignClicksResponse("camp-cache", "retailerC",
                ci.ArgAt<DateTimeOffset>(2), ci.ArgAt<DateTimeOffset>(3),
                TotalClicks: 7, Series: Array.Empty<CampaignMetricPoint>()));

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "retailerC");

        // Pin the query window so both calls hash to the same cache key.
        var to = DateTimeOffset.UtcNow;
        var from = to.AddHours(-1);
        var url = $"/ad/camp-cache/clicks?from={from:O}&to={to:O}";

        _ = await client.GetAsync(url);
        _ = await client.GetAsync(url);

        await _factory.Repository.Received(1).GetClicksAsync(
            "retailerC", "camp-cache",
            Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }
}

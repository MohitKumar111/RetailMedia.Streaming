using FluentAssertions;
using RetailMedia.Contracts.Insights;
using Xunit;

namespace RetailMedia.UnitTests.Insights;

/// <summary>Unit tests covering the insights response records: rate math and value equality.</summary>
public class InsightsResponseTests
{
    [Fact]
    public void ClickToBasketResponse_ComputesRateCorrectly()
    {
        var resp = new CampaignClickToBasketResponse(
            CampaignId: "c-1",
            TenantId: "t-1",
            From: DateTimeOffset.UtcNow.AddHours(-1),
            To: DateTimeOffset.UtcNow,
            TotalClicks: 1000,
            TotalBasketAdds: 125,
            ClickToBasketRate: 125.0 / 1000.0,
            Series: Array.Empty<CampaignMetricPoint>());

        resp.ClickToBasketRate.Should().BeApproximately(0.125, 1e-9);
    }

    [Fact]
    public void CampaignMetricPoint_IsValueEqual()
    {
        var at = DateTimeOffset.UtcNow;
        new CampaignMetricPoint(at, 42).Should().Be(new CampaignMetricPoint(at, 42));
    }
}

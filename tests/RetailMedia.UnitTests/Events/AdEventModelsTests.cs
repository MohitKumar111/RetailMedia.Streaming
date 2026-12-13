using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using RetailMedia.Contracts.Events;
using Xunit;

namespace RetailMedia.UnitTests.Events;

/// <summary>Unit tests covering defaults, validation attributes, and record equality on the event DTOs.</summary>
public class AdEventModelsTests
{
    [Fact]
    public void ImpressionEvent_DefaultsEventIdAndTimestamp()
    {
        var evt = new ImpressionEvent
        {
            TenantId = "retailerA",
            CampaignId = "camp-1",
            UserId = "u-42"
        };

        evt.EventId.Should().NotBe(Guid.Empty);
        evt.OccurredAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void ClickEvent_WithRecordInit_RetainsProvidedFields()
    {
        var id = Guid.NewGuid();
        var at = DateTimeOffset.UtcNow.AddMinutes(-5);
        var evt = new ClickEvent
        {
            EventId = id,
            TenantId = "retailerB",
            CampaignId = "camp-9",
            UserId = "u-1",
            OccurredAt = at,
            PlacementId = "home-hero"
        };

        evt.EventId.Should().Be(id);
        evt.OccurredAt.Should().Be(at);
        evt.PlacementId.Should().Be("home-hero");
    }

    [Fact]
    public void ClickToBasketEvent_RequiresClickEventId_WhenValidatedExplicitly()
    {
        var evt = new ClickToBasketEvent
        {
            TenantId = "retailerA",
            CampaignId = "camp-1",
            UserId = "u-42",
            Quantity = 2
            // ClickEventId omitted on purpose
        };

        var ctx = new ValidationContext(evt);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(evt, ctx, results, validateAllProperties: true);

        isValid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains(nameof(ClickToBasketEvent.ClickEventId)));
    }

    [Theory]
    [InlineData(AdEventType.Impression, 1)]
    [InlineData(AdEventType.Click, 2)]
    [InlineData(AdEventType.ClickToBasket, 3)]
    public void AdEventType_PreservesNumericValuesForWireCompatibility(AdEventType type, int expected)
    {
        ((int)type).Should().Be(expected);
    }
}

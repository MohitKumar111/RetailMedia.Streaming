namespace RetailMedia.Contracts.Events;

/// <summary>Fires when an ad placement is rendered to a shopper.</summary>
public sealed record ImpressionEvent : AdEventBase
{
    /// <summary>Slot or shelf where the ad was shown (e.g. <c>home-hero</c>, <c>search-top</c>).</summary>
    public string? PlacementId { get; init; }
}

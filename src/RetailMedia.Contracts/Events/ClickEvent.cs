namespace RetailMedia.Contracts.Events;

/// <summary>Fires when a shopper clicks a rendered ad placement.</summary>
public sealed record ClickEvent : AdEventBase
{
    /// <summary>Page the click originated from.</summary>
    public string? ReferrerUrl { get; init; }

    /// <summary>Slot or shelf that was clicked.</summary>
    public string? PlacementId { get; init; }
}

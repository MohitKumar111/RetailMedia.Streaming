using System.ComponentModel.DataAnnotations;

namespace RetailMedia.Contracts.Events;

/// <summary>
/// Fires when a shopper adds an item to the basket after a prior ad click;
/// <see cref="ClickEventId"/> links this event back to the originating click.
/// </summary>
public sealed record ClickToBasketEvent : AdEventBase
{
    /// <summary><see cref="AdEventBase.EventId"/> of the preceding click — the attribution join key.</summary>
    [Required] public Guid ClickEventId { get; init; }

    /// <summary>Number of units added.</summary>
    public int Quantity { get; init; } = 1;

    /// <summary>Unit price at the moment the item entered the basket.</summary>
    public decimal? UnitPrice { get; init; }

    /// <summary>ISO-4217 currency code (e.g. <c>GBP</c>, <c>EUR</c>).</summary>
    public string? CurrencyCode { get; init; }
}

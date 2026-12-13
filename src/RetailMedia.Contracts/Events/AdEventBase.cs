using System.ComponentModel.DataAnnotations;

namespace RetailMedia.Contracts.Events;

/// <summary>Common fields shared by every ad-engagement event published to Pub/Sub.</summary>
public abstract record AdEventBase
{
    /// <summary>Caller-generated idempotency key; defaults to a fresh GUID.</summary>
    [Required] public Guid EventId { get; init; } = Guid.NewGuid();

    /// <summary>Retailer identifier used to route the event to a tenant-segregated Pub/Sub topic.</summary>
    [Required] public string TenantId { get; init; } = default!;

    /// <summary>Campaign the event belongs to; overwritten from the URL route in the Ingest API.</summary>
    [Required] public string CampaignId { get; init; } = default!;

    /// <summary>Stable shopper identifier (hashed cookie / account ID).</summary>
    [Required] public string UserId { get; init; } = default!;

    /// <summary>Browser or app session identifier (optional).</summary>
    public string? SessionId { get; init; }

    /// <summary>Product SKU the event concerns, when applicable.</summary>
    public string? ProductId { get; init; }

    /// <summary>Device class — <c>mobile</c>, <c>desktop</c>, <c>tablet</c>, etc.</summary>
    public string? DeviceType { get; init; }

    /// <summary>ISO-3166 alpha-2 country code resolved at the edge.</summary>
    public string? CountryCode { get; init; }

    /// <summary>Wall-clock time the event occurred on the client; defaults to <see cref="DateTimeOffset.UtcNow"/>.</summary>
    [Required] public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}

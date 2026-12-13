namespace RetailMedia.Contracts.Events;

/// <summary>Discriminator for the three ad-engagement events captured by the ingest API.</summary>
public enum AdEventType
{
    Impression = 1,
    Click = 2,
    ClickToBasket = 3
}

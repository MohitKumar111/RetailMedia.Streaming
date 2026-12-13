namespace RetailMedia.Infrastructure.Options;

/// <summary>Google Cloud Pub/Sub configuration bound from the <c>PubSub</c> section.</summary>
public sealed class PubSubOptions
{
    /// <summary>GCP project that owns the topics.</summary>
    public string ProjectId { get; set; } = default!;

    /// <summary>Prefix for impression topics; concrete name is <c>{Prefix}-{tenantId}</c>.</summary>
    public string ImpressionsTopicPrefix { get; set; } = "retail-media-impressions";

    /// <summary>Prefix for click topics.</summary>
    public string ClicksTopicPrefix { get; set; } = "retail-media-clicks";

    /// <summary>Prefix for click-to-basket topics.</summary>
    public string ClickToBasketTopicPrefix { get; set; } = "retail-media-click-to-basket";

    /// <summary>Dead-letter topic that captures schema-invalid or poison events.</summary>
    public string DeadLetterTopic { get; set; } = "retail-media-dlq";
}

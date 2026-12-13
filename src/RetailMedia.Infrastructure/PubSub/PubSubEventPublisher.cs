using System.Text.Json;
using Google.Cloud.PubSub.V1;
using Google.Protobuf;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RetailMedia.Contracts.Events;
using RetailMedia.Infrastructure.Options;

namespace RetailMedia.Infrastructure.PubSub;

/// <summary>
/// Google Cloud Pub/Sub implementation of <see cref="IEventPublisher"/>.
/// Keeps one <see cref="PublisherClient"/> per topic so batching and ordering settings
/// stay hot across requests.
/// </summary>
public sealed class PubSubEventPublisher(
    IOptions<PubSubOptions> options,
    ILogger<PubSubEventPublisher> logger) : IEventPublisher, IAsyncDisposable
{
    private readonly PubSubOptions _opts = options.Value;
    private readonly Dictionary<string, PublisherClient> _clients = new();

    /// <inheritdoc />
    public async Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : AdEventBase
    {
        var topic = ResolveTopic(evt);
        var client = await GetOrCreateClientAsync(topic);

        var message = BuildMessage(evt);
        var messageId = await client.PublishAsync(message);

        logger.LogDebug("Published {EventType} {EventId} to {Topic} as {MessageId}",
            typeof(TEvent).Name, evt.EventId, topic.TopicId, messageId);
    }

    /// <summary>Resolves the tenant-segregated topic for the given event type.</summary>
    private TopicName ResolveTopic<TEvent>(TEvent evt) where TEvent : AdEventBase
    {
        var prefix = evt switch
        {
            ImpressionEvent => _opts.ImpressionsTopicPrefix,
            ClickEvent => _opts.ClicksTopicPrefix,
            ClickToBasketEvent => _opts.ClickToBasketTopicPrefix,
            _ => throw new InvalidOperationException($"Unknown event type: {typeof(TEvent).Name}")
        };
        return TopicName.FromProjectTopic(_opts.ProjectId, $"{prefix}-{evt.TenantId}");
    }

    /// <summary>Serializes the event and tags the message with routing metadata.</summary>
    private static PubsubMessage BuildMessage<TEvent>(TEvent evt) where TEvent : AdEventBase
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes<object>(evt);
        return new PubsubMessage
        {
            Data = ByteString.CopyFrom(payload),
            OrderingKey = $"{evt.TenantId}:{evt.CampaignId}",
            Attributes =
            {
                ["tenantId"] = evt.TenantId,
                ["campaignId"] = evt.CampaignId,
                ["eventType"] = typeof(TEvent).Name,
                ["schemaVersion"] = "1"
            }
        };
    }

    /// <summary>Lazily builds and caches a batching <see cref="PublisherClient"/> per topic.</summary>
    private async Task<PublisherClient> GetOrCreateClientAsync(TopicName topic)
    {
        if (_clients.TryGetValue(topic.ToString(), out var existing))
            return existing;

        var client = await new PublisherClientBuilder
        {
            TopicName = topic,
            Settings = new PublisherClient.Settings
            {
                EnableMessageOrdering = true,
                BatchingSettings = new Google.Api.Gax.BatchingSettings(
                    elementCountThreshold: 100,
                    byteCountThreshold: 1024 * 1024,
                    delayThreshold: TimeSpan.FromMilliseconds(20))
            }
        }.BuildAsync();

        _clients[topic.ToString()] = client;
        return client;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        foreach (var client in _clients.Values)
            await client.ShutdownAsync(TimeSpan.FromSeconds(5));
    }
}

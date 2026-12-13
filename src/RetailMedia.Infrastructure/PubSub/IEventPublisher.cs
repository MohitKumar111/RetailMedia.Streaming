using RetailMedia.Contracts.Events;

namespace RetailMedia.Infrastructure.PubSub;

/// <summary>Publishes a validated ad-engagement event to the appropriate message bus.</summary>
public interface IEventPublisher
{
    /// <summary>Publishes <paramref name="evt"/> to the tenant-segregated topic that matches its type.</summary>
    Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : AdEventBase;
}

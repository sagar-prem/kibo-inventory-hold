namespace InventoryHold.Domain.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync<T>(string routingKey, T @event, CancellationToken ct = default) where T : class;
}

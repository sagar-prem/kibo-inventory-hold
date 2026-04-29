using InventoryHold.Contracts.Requests;

namespace InventoryHold.Contracts.Events;

public sealed class HoldReleasedEvent
{
    public string EventId { get; set; } = Guid.NewGuid().ToString();
    public string EventType { get; set; } = "hold.released";
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string HoldId { get; set; } = string.Empty;
    public List<HoldItemDto> Items { get; set; } = new();
}

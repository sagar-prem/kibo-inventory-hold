using InventoryHold.Contracts.Requests;

namespace InventoryHold.Contracts.Events;

public sealed class HoldExpiredEvent
{
    public string EventId { get; set; } = Guid.NewGuid().ToString();
    public string EventType { get; set; } = "hold.expired";
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string HoldId { get; set; } = string.Empty;
    public List<HoldItemDto> Items { get; set; } = new();
    public DateTime ExpiredAt { get; set; }
}

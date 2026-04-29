using InventoryHold.Contracts.Enums;
using InventoryHold.Contracts.Requests;

namespace InventoryHold.Contracts.Responses;

public sealed class HoldResponse
{
    public string Id { get; set; } = string.Empty;
    public List<HoldItemDto> Items { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public int? SecondsRemaining { get; set; }
}

namespace InventoryHold.Contracts.Requests;

public sealed class CreateHoldRequest
{
    public List<HoldItemDto> Items { get; set; } = new();
    public int? TtlMinutes { get; set; }
}

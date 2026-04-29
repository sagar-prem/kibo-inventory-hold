namespace InventoryHold.Contracts.Requests;

public sealed class HoldItemDto
{
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

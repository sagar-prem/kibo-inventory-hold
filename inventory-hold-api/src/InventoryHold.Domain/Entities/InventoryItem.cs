namespace InventoryHold.Domain.Entities;

public sealed class InventoryItem
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int AvailableQty { get; set; }
    public DateTime UpdatedAt { get; set; }
}

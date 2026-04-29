namespace InventoryHold.Domain.Entities;

public sealed class HoldLine
{
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

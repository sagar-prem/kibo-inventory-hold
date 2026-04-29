namespace InventoryHold.Domain.Configuration;

public sealed class HoldOptions
{
    public const string SectionName = "Hold";
    public int DefaultTtlMinutes { get; set; } = 15;
    public int SweeperIntervalSeconds { get; set; } = 30;
    public int InventoryCacheTtlSeconds { get; set; } = 30;
}

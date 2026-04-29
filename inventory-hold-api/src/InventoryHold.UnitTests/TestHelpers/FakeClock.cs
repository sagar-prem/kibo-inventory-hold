using InventoryHold.Domain.Abstractions;

namespace InventoryHold.UnitTests.TestHelpers;

public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public void Advance(TimeSpan span) => UtcNow = UtcNow.Add(span);
}

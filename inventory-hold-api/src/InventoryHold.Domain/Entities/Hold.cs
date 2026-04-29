using InventoryHold.Contracts.Enums;

namespace InventoryHold.Domain.Entities;

public sealed class Hold
{
    public string Id { get; set; } = string.Empty;
    public List<HoldLine> Items { get; set; } = new();
    public HoldStatus Status { get; set; } = HoldStatus.Active;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ReleasedAt { get; set; }

    public bool IsExpiredAt(DateTime nowUtc) => nowUtc >= ExpiresAt;

    public static Hold Create(IEnumerable<HoldLine> items, DateTime nowUtc, TimeSpan ttl)
    {
        var lines = items?.ToList() ?? new List<HoldLine>();
        if (lines.Count == 0)
            throw new ArgumentException("Hold must contain at least one item.", nameof(items));
        if (lines.GroupBy(i => i.Sku).Any(g => g.Count() > 1))
            throw new ArgumentException("Duplicate SKUs in hold.", nameof(items));
        if (lines.Any(i => i.Quantity <= 0))
            throw new ArgumentException("All quantities must be positive.", nameof(items));
        if (ttl <= TimeSpan.Zero)
            throw new ArgumentException("TTL must be positive.", nameof(ttl));

        return new Hold
        {
            Id = Guid.NewGuid().ToString(),
            Items = lines,
            Status = HoldStatus.Active,
            CreatedAt = nowUtc,
            ExpiresAt = nowUtc + ttl
        };
    }
}

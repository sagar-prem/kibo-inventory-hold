using InventoryHold.Contracts.Enums;
using InventoryHold.Domain.Entities;
using MongoDB.Bson.Serialization.Attributes;

namespace InventoryHold.Infrastructure.Persistence;

[BsonIgnoreExtraElements]
public sealed class HoldDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public List<HoldLineDocument> Items { get; set; } = new();

    [BsonRepresentation(MongoDB.Bson.BsonType.String)]
    public HoldStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ReleasedAt { get; set; }

    public Hold ToDomain() => new()
    {
        Id = Id,
        Items = Items.Select(i => new HoldLine { Sku = i.Sku, Quantity = i.Quantity }).ToList(),
        Status = Status,
        CreatedAt = CreatedAt,
        ExpiresAt = ExpiresAt,
        ReleasedAt = ReleasedAt
    };

    public static HoldDocument FromDomain(Hold h) => new()
    {
        Id = h.Id,
        Items = h.Items.Select(i => new HoldLineDocument { Sku = i.Sku, Quantity = i.Quantity }).ToList(),
        Status = h.Status,
        CreatedAt = h.CreatedAt,
        ExpiresAt = h.ExpiresAt,
        ReleasedAt = h.ReleasedAt
    };
}

public sealed class HoldLineDocument
{
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

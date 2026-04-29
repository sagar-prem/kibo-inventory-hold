using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using MongoDB.Driver;

namespace InventoryHold.Infrastructure.Persistence;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly MongoContext _ctx;
    private readonly IClock _clock;

    public InventoryRepository(MongoContext ctx, IClock clock)
    {
        _ctx = ctx;
        _clock = clock;
    }

    public async Task<IReadOnlyList<InventoryItem>> GetAllAsync(CancellationToken ct = default)
    {
        return await _ctx.Inventory.Find(FilterDefinition<InventoryItem>.Empty).ToListAsync(ct);
    }

    public async Task<InventoryItem?> GetBySkuAsync(string sku, CancellationToken ct = default)
    {
        return await _ctx.Inventory
            .Find(Builders<InventoryItem>.Filter.Eq(i => i.Sku, sku))
            .FirstOrDefaultAsync(ct);
    }

    public Task<InventoryItem?> TryDeductAsync(string sku, int quantity, CancellationToken ct = default)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));

        var filter = Builders<InventoryItem>.Filter.And(
            Builders<InventoryItem>.Filter.Eq(i => i.Sku, sku),
            Builders<InventoryItem>.Filter.Gte(i => i.AvailableQty, quantity));

        var update = Builders<InventoryItem>.Update
            .Inc(i => i.AvailableQty, -quantity)
            .Set(i => i.UpdatedAt, _clock.UtcNow);

        var options = new FindOneAndUpdateOptions<InventoryItem>
        {
            ReturnDocument = ReturnDocument.After
        };

        return _ctx.Inventory.FindOneAndUpdateAsync(filter, update, options, ct)!;
    }

    public Task<InventoryItem?> RestoreAsync(string sku, int quantity, CancellationToken ct = default)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));

        var filter = Builders<InventoryItem>.Filter.Eq(i => i.Sku, sku);
        var update = Builders<InventoryItem>.Update
            .Inc(i => i.AvailableQty, quantity)
            .Set(i => i.UpdatedAt, _clock.UtcNow);

        var options = new FindOneAndUpdateOptions<InventoryItem>
        {
            ReturnDocument = ReturnDocument.After
        };

        return _ctx.Inventory.FindOneAndUpdateAsync(filter, update, options, ct)!;
    }

    public async Task UpsertAsync(InventoryItem item, CancellationToken ct = default)
    {
        item.UpdatedAt = _clock.UtcNow;
        var filter = Builders<InventoryItem>.Filter.Eq(i => i.Sku, item.Sku);
        await _ctx.Inventory.ReplaceOneAsync(filter, item,
            new ReplaceOptions { IsUpsert = true }, ct);
    }
}

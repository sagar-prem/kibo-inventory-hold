using InventoryHold.Contracts.Enums;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using MongoDB.Driver;

namespace InventoryHold.Infrastructure.Persistence;

public sealed class HoldRepository : IHoldRepository
{
    private readonly MongoContext _ctx;

    public HoldRepository(MongoContext ctx)
    {
        _ctx = ctx;
    }

    public async Task InsertAsync(Hold hold, CancellationToken ct = default)
    {
        await _ctx.Holds.InsertOneAsync(HoldDocument.FromDomain(hold), cancellationToken: ct);
    }

    public async Task<Hold?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var doc = await _ctx.Holds
            .Find(Builders<HoldDocument>.Filter.Eq(h => h.Id, id))
            .FirstOrDefaultAsync(ct);
        return doc?.ToDomain();
    }

    public async Task<IReadOnlyList<Hold>> GetActiveAsync(CancellationToken ct = default)
    {
        var docs = await _ctx.Holds
            .Find(Builders<HoldDocument>.Filter.Eq(h => h.Status, HoldStatus.Active))
            .SortByDescending(h => h.CreatedAt)
            .ToListAsync(ct);
        return docs.Select(d => d.ToDomain()).ToList();
    }

    public async Task<Hold?> TryTransitionFromActiveAsync(
        string id, HoldStatus target, DateTime nowUtc, CancellationToken ct = default)
    {
        var filter = Builders<HoldDocument>.Filter.And(
            Builders<HoldDocument>.Filter.Eq(h => h.Id, id),
            Builders<HoldDocument>.Filter.Eq(h => h.Status, HoldStatus.Active));

        var updateDef = Builders<HoldDocument>.Update.Set(h => h.Status, target);
        if (target == HoldStatus.Released)
            updateDef = updateDef.Set(h => h.ReleasedAt, nowUtc);

        var options = new FindOneAndUpdateOptions<HoldDocument>
        {
            ReturnDocument = ReturnDocument.After
        };

        var doc = await _ctx.Holds.FindOneAndUpdateAsync(filter, updateDef, options, ct);
        return doc?.ToDomain();
    }

    public async Task<IReadOnlyList<Hold>> FindExpiredActiveAsync(DateTime nowUtc, CancellationToken ct = default)
    {
        var filter = Builders<HoldDocument>.Filter.And(
            Builders<HoldDocument>.Filter.Eq(h => h.Status, HoldStatus.Active),
            Builders<HoldDocument>.Filter.Lt(h => h.ExpiresAt, nowUtc));

        var docs = await _ctx.Holds.Find(filter).Limit(500).ToListAsync(ct);
        return docs.Select(d => d.ToDomain()).ToList();
    }
}

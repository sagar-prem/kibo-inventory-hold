using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace InventoryHold.Infrastructure.Persistence;

public sealed class MongoIndexInitializer : IHostedService
{
    private readonly MongoContext _ctx;
    private readonly ILogger<MongoIndexInitializer> _logger;

    public MongoIndexInitializer(MongoContext ctx, ILogger<MongoIndexInitializer> logger)
    {
        _ctx = ctx;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var inventoryKeys = Builders<Domain.Entities.InventoryItem>.IndexKeys.Ascending(i => i.Sku);
            await _ctx.Inventory.Indexes.CreateOneAsync(
                new CreateIndexModel<Domain.Entities.InventoryItem>(
                    inventoryKeys,
                    new CreateIndexOptions { Unique = true, Name = "ix_inventory_sku" }),
                cancellationToken: cancellationToken);

            var holdsStatusExpiry = Builders<HoldDocument>.IndexKeys
                .Ascending(h => h.Status)
                .Ascending(h => h.ExpiresAt);
            await _ctx.Holds.Indexes.CreateOneAsync(
                new CreateIndexModel<HoldDocument>(
                    holdsStatusExpiry,
                    new CreateIndexOptions { Name = "ix_holds_status_expiresAt" }),
                cancellationToken: cancellationToken);

            var holdsCreated = Builders<HoldDocument>.IndexKeys.Descending(h => h.CreatedAt);
            await _ctx.Holds.Indexes.CreateOneAsync(
                new CreateIndexModel<HoldDocument>(
                    holdsCreated,
                    new CreateIndexOptions { Name = "ix_holds_createdAt" }),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create MongoDB indexes");
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

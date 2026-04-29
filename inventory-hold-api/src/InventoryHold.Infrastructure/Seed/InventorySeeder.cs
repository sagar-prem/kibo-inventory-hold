using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InventoryHold.Infrastructure.Seed;

public sealed class InventorySeeder : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<InventorySeeder> _logger;

    public InventorySeeder(IServiceProvider services, ILogger<InventorySeeder> logger)
    {
        _services = services;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _services.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
            var clock = scope.ServiceProvider.GetRequiredService<IClock>();

            var existing = await repo.GetAllAsync(cancellationToken);
            if (existing.Count >= 5)
            {
                _logger.LogInformation("Inventory already seeded with {Count} items, skipping.", existing.Count);
                return;
            }

            var products = new[]
            {
                new InventoryItem { Sku = "SKU-001", Name = "Mechanical Keyboard",  AvailableQty = 25 },
                new InventoryItem { Sku = "SKU-002", Name = "Wireless Mouse",       AvailableQty = 50 },
                new InventoryItem { Sku = "SKU-003", Name = "27-inch Monitor",      AvailableQty = 12 },
                new InventoryItem { Sku = "SKU-004", Name = "USB-C Hub",            AvailableQty = 40 },
                new InventoryItem { Sku = "SKU-005", Name = "Noise-cancelling Headphones", AvailableQty = 18 },
                new InventoryItem { Sku = "SKU-006", Name = "1080p Webcam",         AvailableQty = 30 }
            };

            foreach (var p in products)
            {
                p.UpdatedAt = clock.UtcNow;
                await repo.UpsertAsync(p, cancellationToken);
            }

            _logger.LogInformation("Seeded {Count} inventory items.", products.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Inventory seeding failed");
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

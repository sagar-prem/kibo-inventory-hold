using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Configuration;
using InventoryHold.Domain.Repositories;
using Microsoft.Extensions.Options;

namespace InventoryHold.Domain.Services;

public sealed class InventoryService : IInventoryService
{
    public const string CacheKey = "inventory:list";

    private readonly IInventoryRepository _inventory;
    private readonly ICacheStore _cache;
    private readonly TimeSpan _cacheTtl;

    public InventoryService(
        IInventoryRepository inventory,
        ICacheStore cache,
        IOptions<HoldOptions> options)
    {
        _inventory = inventory;
        _cache = cache;
        _cacheTtl = TimeSpan.FromSeconds(options.Value.InventoryCacheTtlSeconds);
    }

    public async Task<IReadOnlyList<InventoryItemResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync<List<InventoryItemResponse>>(CacheKey, ct);
        if (cached is not null) return cached;

        var items = await _inventory.GetAllAsync(ct);
        var dto = items
            .OrderBy(i => i.Sku)
            .Select(i => new InventoryItemResponse
            {
                Sku = i.Sku,
                Name = i.Name,
                AvailableQty = i.AvailableQty,
                UpdatedAt = i.UpdatedAt
            })
            .ToList();

        await _cache.SetAsync(CacheKey, dto, _cacheTtl, ct);
        return dto;
    }
}

using InventoryHold.Domain.Entities;

namespace InventoryHold.Domain.Repositories;

public interface IInventoryRepository
{
    Task<IReadOnlyList<InventoryItem>> GetAllAsync(CancellationToken ct = default);

    Task<InventoryItem?> GetBySkuAsync(string sku, CancellationToken ct = default);

    /// <summary>
    /// Atomic conditional decrement. Returns the updated item or null if
    /// either the SKU is missing or stock is insufficient.
    /// </summary>
    Task<InventoryItem?> TryDeductAsync(string sku, int quantity, CancellationToken ct = default);

    /// <summary>
    /// Atomic increment used to restore stock on release / expire / rollback.
    /// </summary>
    Task<InventoryItem?> RestoreAsync(string sku, int quantity, CancellationToken ct = default);

    Task UpsertAsync(InventoryItem item, CancellationToken ct = default);
}

using InventoryHold.Contracts.Responses;

namespace InventoryHold.Domain.Services;

public interface IInventoryService
{
    Task<IReadOnlyList<InventoryItemResponse>> GetAllAsync(CancellationToken ct = default);
}

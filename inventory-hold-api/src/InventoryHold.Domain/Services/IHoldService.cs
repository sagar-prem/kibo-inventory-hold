using InventoryHold.Contracts.Requests;
using InventoryHold.Contracts.Responses;

namespace InventoryHold.Domain.Services;

public interface IHoldService
{
    Task<HoldResponse> CreateAsync(CreateHoldRequest request, CancellationToken ct = default);
    Task<HoldResponse> GetAsync(string id, CancellationToken ct = default);
    Task<HoldResponse> ReleaseAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<HoldResponse>> GetActiveAsync(CancellationToken ct = default);
    Task<int> SweepExpiredAsync(CancellationToken ct = default);
}

using InventoryHold.Contracts.Enums;
using InventoryHold.Domain.Entities;

namespace InventoryHold.Domain.Repositories;

public interface IHoldRepository
{
    Task InsertAsync(Hold hold, CancellationToken ct = default);
    Task<Hold?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<Hold>> GetActiveAsync(CancellationToken ct = default);

    /// <summary>
    /// Atomically transitions a hold from Active to the given target status.
    /// Returns the updated hold if the transition won, otherwise null.
    /// </summary>
    Task<Hold?> TryTransitionFromActiveAsync(
        string id,
        HoldStatus target,
        DateTime nowUtc,
        CancellationToken ct = default);

    /// <summary>
    /// Returns active holds whose ExpiresAt is in the past (used by sweeper).
    /// </summary>
    Task<IReadOnlyList<Hold>> FindExpiredActiveAsync(DateTime nowUtc, CancellationToken ct = default);
}

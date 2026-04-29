using InventoryHold.Contracts.Enums;
using InventoryHold.Contracts.Events;
using InventoryHold.Contracts.Requests;
using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Configuration;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Exceptions;
using InventoryHold.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InventoryHold.Domain.Services;

public sealed class HoldService : IHoldService
{
    public const string RoutingKeyCreated = "hold.created";
    public const string RoutingKeyReleased = "hold.released";
    public const string RoutingKeyExpired = "hold.expired";

    private readonly IHoldRepository _holds;
    private readonly IInventoryRepository _inventory;
    private readonly ICacheStore _cache;
    private readonly IEventPublisher _publisher;
    private readonly IClock _clock;
    private readonly HoldOptions _options;
    private readonly ILogger<HoldService> _logger;

    public HoldService(
        IHoldRepository holds,
        IInventoryRepository inventory,
        ICacheStore cache,
        IEventPublisher publisher,
        IClock clock,
        IOptions<HoldOptions> options,
        ILogger<HoldService> logger)
    {
        _holds = holds;
        _inventory = inventory;
        _cache = cache;
        _publisher = publisher;
        _clock = clock;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<HoldResponse> CreateAsync(CreateHoldRequest request, CancellationToken ct = default)
    {
        var ttl = TimeSpan.FromMinutes(request.TtlMinutes ?? _options.DefaultTtlMinutes);
        var lines = request.Items
            .Select(i => new HoldLine { Sku = i.Sku, Quantity = i.Quantity })
            .ToList();

        // Domain invariants enforced inside the aggregate factory.
        var hold = Hold.Create(lines, _clock.UtcNow, ttl);

        // Atomic deduction per line, with compensating rollback on failure.
        var deducted = new List<HoldLine>();
        try
        {
            foreach (var line in lines)
            {
                var ok = await _inventory.TryDeductAsync(line.Sku, line.Quantity, ct);
                if (ok is null)
                    throw new InsufficientStockException(line.Sku, line.Quantity);
                deducted.Add(line);
            }
        }
        catch
        {
            foreach (var line in deducted)
            {
                try
                {
                    await _inventory.RestoreAsync(line.Sku, line.Quantity, ct);
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx,
                        "Compensating restore failed for SKU {Sku} qty {Qty}", line.Sku, line.Quantity);
                }
            }
            throw;
        }

        await _holds.InsertAsync(hold, ct);

        await _cache.RemoveAsync(InventoryService.CacheKey, ct);

        await SafePublishAsync(RoutingKeyCreated, new HoldCreatedEvent
        {
            HoldId = hold.Id,
            Items = lines.Select(l => new HoldItemDto { Sku = l.Sku, Quantity = l.Quantity }).ToList(),
            ExpiresAt = hold.ExpiresAt
        }, ct);

        return ToResponse(hold);
    }

    public async Task<HoldResponse> GetAsync(string id, CancellationToken ct = default)
    {
        var hold = await _holds.GetByIdAsync(id, ct)
                   ?? throw new HoldNotFoundException(id);

        // Reflect expiry in the read model even if the sweeper hasn't run yet.
        if (hold.Status == HoldStatus.Active && hold.IsExpiredAt(_clock.UtcNow))
            hold.Status = HoldStatus.Expired;

        return ToResponse(hold);
    }

    public async Task<IReadOnlyList<HoldResponse>> GetActiveAsync(CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var active = await _holds.GetActiveAsync(ct);
        return active
            .Select(h =>
            {
                if (h.IsExpiredAt(now)) h.Status = HoldStatus.Expired;
                return ToResponse(h);
            })
            .ToList();
    }

    public async Task<HoldResponse> ReleaseAsync(string id, CancellationToken ct = default)
    {
        var existing = await _holds.GetByIdAsync(id, ct)
                       ?? throw new HoldNotFoundException(id);

        if (existing.Status == HoldStatus.Released)
            throw new HoldAlreadyReleasedException(id);

        if (existing.Status == HoldStatus.Expired || existing.IsExpiredAt(_clock.UtcNow))
            throw new HoldAlreadyExpiredException(id);

        var transitioned = await _holds.TryTransitionFromActiveAsync(id, HoldStatus.Released, _clock.UtcNow, ct);
        if (transitioned is null)
        {
            // Lost the race to the sweeper or to another release call.
            var refreshed = await _holds.GetByIdAsync(id, ct);
            if (refreshed is null) throw new HoldNotFoundException(id);
            if (refreshed.Status == HoldStatus.Released) throw new HoldAlreadyReleasedException(id);
            throw new HoldAlreadyExpiredException(id);
        }

        foreach (var line in transitioned.Items)
            await _inventory.RestoreAsync(line.Sku, line.Quantity, ct);

        await _cache.RemoveAsync(InventoryService.CacheKey, ct);

        await SafePublishAsync(RoutingKeyReleased, new HoldReleasedEvent
        {
            HoldId = transitioned.Id,
            Items = transitioned.Items
                .Select(l => new HoldItemDto { Sku = l.Sku, Quantity = l.Quantity })
                .ToList()
        }, ct);

        return ToResponse(transitioned);
    }

    public async Task<int> SweepExpiredAsync(CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var candidates = await _holds.FindExpiredActiveAsync(now, ct);
        var swept = 0;

        foreach (var candidate in candidates)
        {
            if (ct.IsCancellationRequested) break;

            var won = await _holds.TryTransitionFromActiveAsync(candidate.Id, HoldStatus.Expired, now, ct);
            if (won is null) continue;

            foreach (var line in won.Items)
                await _inventory.RestoreAsync(line.Sku, line.Quantity, ct);

            await _cache.RemoveAsync(InventoryService.CacheKey, ct);

            await SafePublishAsync(RoutingKeyExpired, new HoldExpiredEvent
            {
                HoldId = won.Id,
                Items = won.Items
                    .Select(l => new HoldItemDto { Sku = l.Sku, Quantity = l.Quantity })
                    .ToList(),
                ExpiredAt = now
            }, ct);

            swept++;
        }

        return swept;
    }

    private async Task SafePublishAsync<T>(string routingKey, T @event, CancellationToken ct) where T : class
    {
        try
        {
            await _publisher.PublishAsync(routingKey, @event, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {RoutingKey}", routingKey);
        }
    }

    private HoldResponse ToResponse(Hold hold)
    {
        var secondsRemaining = hold.Status == HoldStatus.Active
            ? Math.Max(0, (int)(hold.ExpiresAt - _clock.UtcNow).TotalSeconds)
            : (int?)null;

        return new HoldResponse
        {
            Id = hold.Id,
            Items = hold.Items
                .Select(l => new HoldItemDto { Sku = l.Sku, Quantity = l.Quantity })
                .ToList(),
            Status = hold.Status.ToString(),
            CreatedAt = hold.CreatedAt,
            ExpiresAt = hold.ExpiresAt,
            ReleasedAt = hold.ReleasedAt,
            SecondsRemaining = secondsRemaining
        };
    }
}

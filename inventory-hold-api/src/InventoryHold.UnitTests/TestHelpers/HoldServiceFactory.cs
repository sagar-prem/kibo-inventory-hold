using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Configuration;
using InventoryHold.Domain.Repositories;
using InventoryHold.Domain.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace InventoryHold.UnitTests.TestHelpers;

internal static class HoldServiceFactory
{
    public static HoldService Build(
        IHoldRepository holds,
        IInventoryRepository inventory,
        ICacheStore cache,
        IEventPublisher publisher,
        IClock clock,
        HoldOptions? options = null)
    {
        return new HoldService(
            holds,
            inventory,
            cache,
            publisher,
            clock,
            Options.Create(options ?? new HoldOptions()),
            NullLogger<HoldService>.Instance);
    }
}

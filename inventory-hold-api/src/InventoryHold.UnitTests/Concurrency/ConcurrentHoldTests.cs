using InventoryHold.Contracts.Requests;
using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Exceptions;
using InventoryHold.Domain.Repositories;
using InventoryHold.UnitTests.TestHelpers;
using NSubstitute;
using NUnit.Framework;

namespace InventoryHold.UnitTests.Concurrency;

[TestFixture]
public class ConcurrentHoldTests
{
    /// <summary>
    /// Two hold creation requests race for the last unit of stock.
    /// The fake repository simulates Mongo's atomic findOneAndUpdate via
    /// Interlocked.Decrement on a shared counter — exactly one caller wins
    /// and the other receives null (i.e. InsufficientStock).
    /// </summary>
    [Test]
    public async Task TwoConcurrentCreates_ForLastUnit_OnlyOneWins()
    {
        var stock = 1;
        var inventory = Substitute.For<IInventoryRepository>();

        inventory
            .TryDeductAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var qty = call.ArgAt<int>(1);
                while (true)
                {
                    var current = Volatile.Read(ref stock);
                    if (current < qty) return Task.FromResult<InventoryItem?>(null);
                    if (Interlocked.CompareExchange(ref stock, current - qty, current) == current)
                        return Task.FromResult<InventoryItem?>(new InventoryItem
                        {
                            Sku = "SKU-1",
                            AvailableQty = current - qty
                        });
                }
            });

        // Restore should never be called for the loser; for the winner there's no rollback either
        // because we only have one line. We still wire a no-op for safety.
        inventory.RestoreAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                Interlocked.Add(ref stock, call.ArgAt<int>(1));
                return Task.FromResult<InventoryItem?>(new InventoryItem
                {
                    Sku = call.ArgAt<string>(0),
                    AvailableQty = stock
                });
            });

        var holds = Substitute.For<IHoldRepository>();
        var cache = Substitute.For<ICacheStore>();
        var publisher = Substitute.For<IEventPublisher>();
        var clock = new FakeClock();

        var sut = HoldServiceFactory.Build(holds, inventory, cache, publisher, clock);

        var request = new CreateHoldRequest
        {
            Items = new List<HoldItemDto> { new() { Sku = "SKU-1", Quantity = 1 } }
        };

        var t1 = Task.Run(() => sut.CreateAsync(request));
        var t2 = Task.Run(() => sut.CreateAsync(request));

        var results = await Task.WhenAll(
            Wrap(t1),
            Wrap(t2));

        var successes = results.Count(r => r.success);
        var insufficient = results.Count(r => r.error is InsufficientStockException);

        Assert.That(successes, Is.EqualTo(1), "Exactly one request must succeed.");
        Assert.That(insufficient, Is.EqualTo(1), "The other must fail with InsufficientStockException.");
        Assert.That(stock, Is.EqualTo(0), "Stock must end at 0 — no double deduction or unexpected restore.");
    }

    private static async Task<(bool success, Exception? error)> Wrap(Task task)
    {
        try { await task; return (true, null); }
        catch (Exception ex) { return (false, ex); }
    }
}

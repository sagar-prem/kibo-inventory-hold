using InventoryHold.Contracts.Enums;
using InventoryHold.Contracts.Events;
using InventoryHold.Contracts.Requests;
using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Exceptions;
using InventoryHold.Domain.Repositories;
using InventoryHold.Domain.Services;
using InventoryHold.UnitTests.TestHelpers;
using NSubstitute;
using NUnit.Framework;

namespace InventoryHold.UnitTests.Domain;

[TestFixture]
public class HoldServiceTests
{
    private IHoldRepository _holds = null!;
    private IInventoryRepository _inventory = null!;
    private ICacheStore _cache = null!;
    private IEventPublisher _publisher = null!;
    private FakeClock _clock = null!;

    [SetUp]
    public void SetUp()
    {
        _holds = Substitute.For<IHoldRepository>();
        _inventory = Substitute.For<IInventoryRepository>();
        _cache = Substitute.For<ICacheStore>();
        _publisher = Substitute.For<IEventPublisher>();
        _clock = new FakeClock();
    }

    private HoldService BuildService() =>
        HoldServiceFactory.Build(_holds, _inventory, _cache, _publisher, _clock);

    [Test]
    public async Task CreateAsync_HappyPath_DeductsAndPublishesAndInvalidatesCache()
    {
        _inventory.TryDeductAsync("SKU-1", 2, Arg.Any<CancellationToken>())
            .Returns(new InventoryItem { Sku = "SKU-1", AvailableQty = 8 });

        var sut = BuildService();
        var request = new CreateHoldRequest
        {
            Items = new List<HoldItemDto> { new() { Sku = "SKU-1", Quantity = 2 } }
        };

        var result = await sut.CreateAsync(request);

        Assert.That(result.Status, Is.EqualTo(HoldStatus.Active.ToString()));
        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.ExpiresAt, Is.EqualTo(_clock.UtcNow.AddMinutes(15)));

        await _holds.Received(1).InsertAsync(Arg.Any<Hold>(), Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveAsync(InventoryService.CacheKey, Arg.Any<CancellationToken>());
        await _publisher.Received(1).PublishAsync(
            HoldService.RoutingKeyCreated,
            Arg.Any<HoldCreatedEvent>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CreateAsync_InsufficientStockOnSecondLine_RollsBackFirstLine()
    {
        _inventory.TryDeductAsync("SKU-1", 2, Arg.Any<CancellationToken>())
            .Returns(new InventoryItem { Sku = "SKU-1", AvailableQty = 5 });
        _inventory.TryDeductAsync("SKU-2", 3, Arg.Any<CancellationToken>())
            .Returns((InventoryItem?)null);

        var sut = BuildService();
        var request = new CreateHoldRequest
        {
            Items =
            {
                new HoldItemDto { Sku = "SKU-1", Quantity = 2 },
                new HoldItemDto { Sku = "SKU-2", Quantity = 3 }
            }
        };

        Assert.ThrowsAsync<InsufficientStockException>(async () => await sut.CreateAsync(request));

        // First line must be restored.
        await _inventory.Received(1).RestoreAsync("SKU-1", 2, Arg.Any<CancellationToken>());
        // Hold must NOT be persisted.
        await _holds.DidNotReceive().InsertAsync(Arg.Any<Hold>(), Arg.Any<CancellationToken>());
        // No event must be published.
        await _publisher.DidNotReceive().PublishAsync(Arg.Any<string>(), Arg.Any<HoldCreatedEvent>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetAsync_WhenActiveButPastExpiresAt_ReturnsExpiredStatus()
    {
        var hold = new Hold
        {
            Id = "h-1",
            Items = new List<HoldLine> { new() { Sku = "SKU-1", Quantity = 1 } },
            Status = HoldStatus.Active,
            CreatedAt = _clock.UtcNow.AddMinutes(-20),
            ExpiresAt = _clock.UtcNow.AddMinutes(-1)
        };
        _holds.GetByIdAsync("h-1", Arg.Any<CancellationToken>()).Returns(hold);

        var sut = BuildService();
        var result = await sut.GetAsync("h-1");

        Assert.That(result.Status, Is.EqualTo(HoldStatus.Expired.ToString()));
    }

    [Test]
    public void GetAsync_WhenMissing_Throws404Equivalent()
    {
        _holds.GetByIdAsync("nope", Arg.Any<CancellationToken>()).Returns((Hold?)null);
        var sut = BuildService();
        Assert.ThrowsAsync<HoldNotFoundException>(async () => await sut.GetAsync("nope"));
    }

    [Test]
    public async Task ReleaseAsync_HappyPath_RestoresInventoryAndPublishes()
    {
        var hold = new Hold
        {
            Id = "h-1",
            Items = new List<HoldLine> { new() { Sku = "SKU-1", Quantity = 4 } },
            Status = HoldStatus.Active,
            CreatedAt = _clock.UtcNow,
            ExpiresAt = _clock.UtcNow.AddMinutes(15)
        };
        _holds.GetByIdAsync("h-1", Arg.Any<CancellationToken>()).Returns(hold);
        _holds.TryTransitionFromActiveAsync("h-1", HoldStatus.Released, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new Hold
            {
                Id = "h-1",
                Items = hold.Items,
                Status = HoldStatus.Released,
                CreatedAt = hold.CreatedAt,
                ExpiresAt = hold.ExpiresAt,
                ReleasedAt = _clock.UtcNow
            });

        var sut = BuildService();
        var result = await sut.ReleaseAsync("h-1");

        Assert.That(result.Status, Is.EqualTo(HoldStatus.Released.ToString()));
        await _inventory.Received(1).RestoreAsync("SKU-1", 4, Arg.Any<CancellationToken>());
        await _publisher.Received(1).PublishAsync(
            HoldService.RoutingKeyReleased,
            Arg.Any<HoldReleasedEvent>(),
            Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveAsync(InventoryService.CacheKey, Arg.Any<CancellationToken>());
    }

    [Test]
    public void ReleaseAsync_WhenAlreadyReleased_ThrowsConflict()
    {
        _holds.GetByIdAsync("h-1", Arg.Any<CancellationToken>()).Returns(new Hold
        {
            Id = "h-1",
            Items = new List<HoldLine> { new() { Sku = "SKU-1", Quantity = 1 } },
            Status = HoldStatus.Released,
            CreatedAt = _clock.UtcNow.AddMinutes(-5),
            ExpiresAt = _clock.UtcNow.AddMinutes(10),
            ReleasedAt = _clock.UtcNow.AddMinutes(-1)
        });

        var sut = BuildService();
        Assert.ThrowsAsync<HoldAlreadyReleasedException>(async () => await sut.ReleaseAsync("h-1"));
    }

    [Test]
    public void ReleaseAsync_WhenAlreadyExpired_ThrowsGone()
    {
        _holds.GetByIdAsync("h-1", Arg.Any<CancellationToken>()).Returns(new Hold
        {
            Id = "h-1",
            Items = new List<HoldLine> { new() { Sku = "SKU-1", Quantity = 1 } },
            Status = HoldStatus.Active,
            CreatedAt = _clock.UtcNow.AddMinutes(-30),
            ExpiresAt = _clock.UtcNow.AddMinutes(-5)
        });

        var sut = BuildService();
        Assert.ThrowsAsync<HoldAlreadyExpiredException>(async () => await sut.ReleaseAsync("h-1"));
    }
}

using InventoryHold.Contracts.Requests;
using InventoryHold.WebApi.Validators;
using NUnit.Framework;

namespace InventoryHold.UnitTests.Validators;

[TestFixture]
public class CreateHoldRequestValidatorTests
{
    private CreateHoldRequestValidator _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new CreateHoldRequestValidator();

    [Test]
    public void Valid_Request_Passes()
    {
        var req = new CreateHoldRequest
        {
            Items = new List<HoldItemDto> { new() { Sku = "SKU-1", Quantity = 2 } }
        };
        var result = _sut.Validate(req);
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Empty_Items_Fails()
    {
        var req = new CreateHoldRequest { Items = new List<HoldItemDto>() };
        var result = _sut.Validate(req);
        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Duplicate_Skus_Fails()
    {
        var req = new CreateHoldRequest
        {
            Items = new List<HoldItemDto>
            {
                new() { Sku = "SKU-1", Quantity = 1 },
                new() { Sku = "SKU-1", Quantity = 2 }
            }
        };
        var result = _sut.Validate(req);
        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Non_Positive_Quantity_Fails()
    {
        var req = new CreateHoldRequest
        {
            Items = new List<HoldItemDto> { new() { Sku = "SKU-1", Quantity = 0 } }
        };
        var result = _sut.Validate(req);
        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Ttl_Out_Of_Range_Fails()
    {
        var req = new CreateHoldRequest
        {
            Items = new List<HoldItemDto> { new() { Sku = "SKU-1", Quantity = 1 } },
            TtlMinutes = 999
        };
        var result = _sut.Validate(req);
        Assert.That(result.IsValid, Is.False);
    }
}

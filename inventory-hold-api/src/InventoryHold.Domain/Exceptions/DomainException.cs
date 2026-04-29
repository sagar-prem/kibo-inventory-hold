namespace InventoryHold.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public string Code { get; }
    protected DomainException(string code, string message) : base(message) => Code = code;
}

public sealed class HoldNotFoundException : DomainException
{
    public HoldNotFoundException(string id)
        : base("hold_not_found", $"Hold '{id}' was not found.") { }
}

public sealed class HoldAlreadyReleasedException : DomainException
{
    public HoldAlreadyReleasedException(string id)
        : base("hold_already_released", $"Hold '{id}' has already been released.") { }
}

public sealed class HoldAlreadyExpiredException : DomainException
{
    public HoldAlreadyExpiredException(string id)
        : base("hold_already_expired", $"Hold '{id}' has already expired.") { }
}

public sealed class InsufficientStockException : DomainException
{
    public string Sku { get; }
    public int Requested { get; }

    public InsufficientStockException(string sku, int requested)
        : base("insufficient_stock", $"Insufficient stock for SKU '{sku}' (requested {requested}).")
    {
        Sku = sku;
        Requested = requested;
    }
}

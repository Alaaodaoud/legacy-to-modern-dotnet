namespace WorkshopDesk.Domain;

/// <summary>Base type for rule violations. The API maps each subtype to an HTTP status.</summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}

/// <summary>The request is well formed but breaks a business rule that the caller can fix (HTTP 422).</summary>
public sealed class RuleViolationException : DomainException
{
    public RuleViolationException(string message) : base(message)
    {
    }
}

/// <summary>The request conflicts with the current state of the data (HTTP 409).</summary>
public abstract class ConflictException : DomainException
{
    protected ConflictException(string message) : base(message)
    {
    }
}

public sealed class InsufficientStockException : ConflictException
{
    public InsufficientStockException(string sku, int requested, int available)
        : base($"Part {sku}: {requested} requested, {available} on hand.")
    {
        Sku = sku;
        Requested = requested;
        Available = available;
    }

    public string Sku { get; }
    public int Requested { get; }
    public int Available { get; }
}

public sealed class InvalidStatusTransitionException : ConflictException
{
    public InvalidStatusTransitionException(WorkOrderStatus from, string action)
        : base($"A work order that is {from} cannot be {action}.")
    {
    }
}

public sealed class DuplicateSkuException : ConflictException
{
    public DuplicateSkuException(string sku) : base($"A part with SKU {sku} already exists.")
    {
    }
}

public sealed class ConcurrencyConflictException : ConflictException
{
    public ConcurrencyConflictException()
        : base("The data changed while the request was running. Reload and try again.")
    {
    }
}

/// <summary>The requested record does not exist (HTTP 404).</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string what, object key) : base($"{what} {key} was not found.")
    {
    }
}

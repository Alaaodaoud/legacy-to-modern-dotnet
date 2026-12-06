namespace WorkshopDesk.Domain;

public enum WorkOrderStatus
{
    Open = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}

public sealed class WorkOrderLine
{
    private WorkOrderLine()
    {
    }

    internal WorkOrderLine(Part part, int quantity)
    {
        PartId = part.Id;
        Sku = part.Sku;
        PartName = part.Name;
        Quantity = quantity;
        UnitPriceCents = part.UnitPriceCents;
    }

    public int Id { get; private set; }
    public int WorkOrderId { get; private set; }
    public int PartId { get; private set; }

    // The price and names are copied at the time of use. A later price change must not rewrite old orders.
    public string Sku { get; private set; } = "";
    public string PartName { get; private set; } = "";
    public int Quantity { get; internal set; }
    public long UnitPriceCents { get; private set; }

    public long TotalCents => Quantity * UnitPriceCents;
}

public sealed class WorkOrder
{
    private readonly List<WorkOrderLine> _lines = new();

    private WorkOrder()
    {
    }

    public WorkOrder(string customerName, string description, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new RuleViolationException("Customer name is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new RuleViolationException("Description is required.");
        }

        CustomerName = customerName.Trim();
        Description = description.Trim();
        CreatedAt = now;
        Status = WorkOrderStatus.Open;
    }

    public int Id { get; private set; }
    public string CustomerName { get; private set; } = "";
    public string Description { get; private set; } = "";
    public WorkOrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public IReadOnlyList<WorkOrderLine> Lines => _lines;

    public long TotalCents => _lines.Sum(line => line.TotalCents);

    public void Start()
    {
        if (Status != WorkOrderStatus.Open)
        {
            throw new InvalidStatusTransitionException(Status, "started");
        }

        Status = WorkOrderStatus.InProgress;
    }

    public void Complete(DateTimeOffset now)
    {
        if (Status != WorkOrderStatus.InProgress)
        {
            throw new InvalidStatusTransitionException(Status, "completed");
        }

        Status = WorkOrderStatus.Completed;
        CompletedAt = now;
    }

    /// <summary>Cancels the order and puts every part used back on the shelf.</summary>
    public void Cancel(IReadOnlyDictionary<int, Part> partsById)
    {
        if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
        {
            throw new InvalidStatusTransitionException(Status, "cancelled");
        }

        foreach (var line in _lines)
        {
            partsById[line.PartId].AdjustStock(line.Quantity);
        }

        Status = WorkOrderStatus.Cancelled;
    }

    /// <summary>Uses a part on this order. Stock is removed in the same unit of work as the line.</summary>
    public void UsePart(Part part, int quantity)
    {
        if (Status is not (WorkOrderStatus.Open or WorkOrderStatus.InProgress))
        {
            throw new InvalidStatusTransitionException(Status, "changed");
        }

        if (quantity <= 0)
        {
            throw new RuleViolationException("Quantity must be at least 1.");
        }

        part.AdjustStock(-quantity);

        var existing = _lines.FirstOrDefault(line => line.PartId == part.Id);
        if (existing is null)
        {
            _lines.Add(new WorkOrderLine(part, quantity));
        }
        else
        {
            existing.Quantity += quantity;
        }
    }
}

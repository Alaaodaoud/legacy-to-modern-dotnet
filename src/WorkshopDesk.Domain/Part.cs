namespace WorkshopDesk.Domain;

/// <summary>A stocked part. Money is stored as whole cents so totals are exact.</summary>
public sealed class Part
{
    private Part()
    {
    }

    public Part(string sku, string name, int stockOnHand, long unitPriceCents)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new RuleViolationException("SKU is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new RuleViolationException("Name is required.");
        }

        if (stockOnHand < 0)
        {
            throw new RuleViolationException("Opening stock cannot be negative.");
        }

        if (unitPriceCents < 0)
        {
            throw new RuleViolationException("Price cannot be negative.");
        }

        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        StockOnHand = stockOnHand;
        UnitPriceCents = unitPriceCents;
    }

    public int Id { get; private set; }
    public string Sku { get; private set; } = "";
    public string Name { get; private set; } = "";
    public int StockOnHand { get; private set; }
    public long UnitPriceCents { get; private set; }

    /// <summary>Optimistic concurrency token. Every stock change bumps it, so two writers cannot both win.</summary>
    public int Version { get; private set; }

    /// <summary>Adds (positive) or removes (negative) stock. Stock can never go below zero.</summary>
    public void AdjustStock(int delta)
    {
        if (delta == 0)
        {
            throw new RuleViolationException("An adjustment of zero does nothing.");
        }

        if (StockOnHand + delta < 0)
        {
            throw new InsufficientStockException(Sku, -delta, StockOnHand);
        }

        StockOnHand += delta;
        Version++;
    }
}

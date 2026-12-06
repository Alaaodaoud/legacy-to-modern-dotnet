using WorkshopDesk.Domain;

namespace WorkshopDesk.UnitTests;

public class PartTests
{
    [Fact]
    public void New_part_normalises_sku_and_name()
    {
        var part = new Part("  brk-pad ", "  Brake pad ", 5, 1_000);

        Assert.Equal("BRK-PAD", part.Sku);
        Assert.Equal("Brake pad", part.Name);
    }

    [Theory]
    [InlineData("", "Name", 1, 1)]
    [InlineData("SKU", " ", 1, 1)]
    [InlineData("SKU", "Name", -1, 1)]
    [InlineData("SKU", "Name", 1, -1)]
    public void New_part_rejects_invalid_input(string sku, string name, int stock, long price)
    {
        Assert.Throws<RuleViolationException>(() => new Part(sku, name, stock, price));
    }

    [Fact]
    public void Adjust_stock_changes_quantity_and_bumps_version()
    {
        var part = new Part("A", "Part", 10, 100);

        part.AdjustStock(-4);
        part.AdjustStock(2);

        Assert.Equal(8, part.StockOnHand);
        Assert.Equal(2, part.Version);
    }

    [Fact]
    public void Stock_cannot_go_below_zero()
    {
        var part = new Part("A", "Part", 3, 100);

        var error = Assert.Throws<InsufficientStockException>(() => part.AdjustStock(-4));

        Assert.Equal(3, part.StockOnHand);
        Assert.Equal(3, error.Available);
        Assert.Equal(4, error.Requested);
    }

    [Fact]
    public void Removing_exactly_the_remaining_stock_is_allowed()
    {
        var part = new Part("A", "Part", 3, 100);

        part.AdjustStock(-3);

        Assert.Equal(0, part.StockOnHand);
    }

    [Fact]
    public void Zero_adjustment_is_rejected()
    {
        var part = new Part("A", "Part", 3, 100);

        Assert.Throws<RuleViolationException>(() => part.AdjustStock(0));
    }
}

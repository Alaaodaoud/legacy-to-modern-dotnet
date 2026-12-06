using WorkshopDesk.Domain;

namespace WorkshopDesk.UnitTests;

public class WorkOrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);

    private static WorkOrder NewOrder() => new("Harbor Taxi Co.", "Brake service", Now);

    // Ids are normally assigned by the database. Tests that merge lines need distinct ones.
    private static Part PartWithId(int id, string sku, int stock, long price)
    {
        var part = new Part(sku, $"Part {sku}", stock, price);
        typeof(Part).GetProperty(nameof(Part.Id))!.SetValue(part, id);
        return part;
    }

    [Fact]
    public void New_order_is_open_and_empty()
    {
        var order = NewOrder();

        Assert.Equal(WorkOrderStatus.Open, order.Status);
        Assert.Empty(order.Lines);
        Assert.Equal(0, order.TotalCents);
    }

    [Theory]
    [InlineData("", "Brake service")]
    [InlineData("Customer", "  ")]
    public void New_order_requires_customer_and_description(string customer, string description)
    {
        Assert.Throws<RuleViolationException>(() => new WorkOrder(customer, description, Now));
    }

    [Fact]
    public void Happy_path_open_start_complete()
    {
        var order = NewOrder();

        order.Start();
        order.Complete(Now.AddHours(3));

        Assert.Equal(WorkOrderStatus.Completed, order.Status);
        Assert.Equal(Now.AddHours(3), order.CompletedAt);
    }

    [Fact]
    public void Cannot_complete_an_order_that_was_never_started()
    {
        var order = NewOrder();

        Assert.Throws<InvalidStatusTransitionException>(() => order.Complete(Now));
    }

    [Fact]
    public void Cannot_start_twice()
    {
        var order = NewOrder();
        order.Start();

        Assert.Throws<InvalidStatusTransitionException>(() => order.Start());
    }

    [Fact]
    public void Using_a_part_removes_stock_and_snapshots_the_price()
    {
        var order = NewOrder();
        var part = PartWithId(1, "BRK", 10, 3_450);

        order.UsePart(part, 2);

        Assert.Equal(8, part.StockOnHand);
        var line = Assert.Single(order.Lines);
        Assert.Equal(3_450, line.UnitPriceCents);
        Assert.Equal(6_900, order.TotalCents);
    }

    [Fact]
    public void Using_the_same_part_twice_merges_into_one_line()
    {
        var order = NewOrder();
        var part = PartWithId(1, "BRK", 10, 1_000);

        order.UsePart(part, 2);
        order.UsePart(part, 3);

        var line = Assert.Single(order.Lines);
        Assert.Equal(5, line.Quantity);
        Assert.Equal(5, part.StockOnHand);
    }

    [Fact]
    public void Total_is_the_exact_sum_of_lines()
    {
        var order = NewOrder();

        // 3 x 0.10 would be 0.30000000000000004 as a double. In cents it is exact.
        order.UsePart(PartWithId(1, "A", 10, 10), 3);
        order.UsePart(PartWithId(2, "B", 10, 1_275), 2);

        Assert.Equal(30 + 2_550, order.TotalCents);
    }

    [Fact]
    public void Using_more_than_the_stock_fails_and_changes_nothing()
    {
        var order = NewOrder();
        var part = PartWithId(1, "BRK", 1, 1_000);

        Assert.Throws<InsufficientStockException>(() => order.UsePart(part, 2));

        Assert.Equal(1, part.StockOnHand);
        Assert.Empty(order.Lines);
    }

    [Fact]
    public void Quantity_must_be_positive()
    {
        var order = NewOrder();

        Assert.Throws<RuleViolationException>(() => order.UsePart(PartWithId(1, "A", 5, 1), 0));
    }

    [Fact]
    public void Cancelling_returns_all_used_parts_to_stock()
    {
        var order = NewOrder();
        var a = PartWithId(1, "A", 10, 100);
        var b = PartWithId(2, "B", 4, 200);
        order.UsePart(a, 3);
        order.UsePart(b, 4);

        order.Cancel(new Dictionary<int, Part> { [1] = a, [2] = b });

        Assert.Equal(WorkOrderStatus.Cancelled, order.Status);
        Assert.Equal(10, a.StockOnHand);
        Assert.Equal(4, b.StockOnHand);
    }

    [Fact]
    public void Completed_orders_are_final()
    {
        var order = NewOrder();
        var part = PartWithId(1, "A", 10, 100);
        order.Start();
        order.Complete(Now);

        Assert.Throws<InvalidStatusTransitionException>(() => order.Cancel(new Dictionary<int, Part>()));
        Assert.Throws<InvalidStatusTransitionException>(() => order.UsePart(part, 1));
        Assert.Equal(10, part.StockOnHand);
    }

    [Fact]
    public void Cancelled_orders_cannot_be_started_or_cancelled_again()
    {
        var order = NewOrder();
        order.Cancel(new Dictionary<int, Part>());

        Assert.Throws<InvalidStatusTransitionException>(() => order.Start());
        Assert.Throws<InvalidStatusTransitionException>(() => order.Cancel(new Dictionary<int, Part>()));
    }
}

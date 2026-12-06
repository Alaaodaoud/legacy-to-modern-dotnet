using System.Net;
using System.Net.Http.Json;
using WorkshopDesk.Application;
using WorkshopDesk.Domain;

namespace WorkshopDesk.IntegrationTests;

public class WorkOrdersApiTests : ApiTestBase
{
    public WorkOrdersApiTests(WorkshopApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Create_returns_201_and_an_open_order()
    {
        var response = await Client.PostAsJsonAsync("/api/work-orders", new CreateWorkOrderRequest("Harbor Taxi Co.", "Brake service"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await ReadAsync<WorkOrderDto>(response);
        Assert.Equal(WorkOrderStatus.Open, order.Status);
        Assert.Equal(0, order.TotalCents);
    }

    [Fact]
    public async Task Using_a_part_decrements_stock_and_totals_the_order()
    {
        var part = await CreatePartAsync(stock: 10, priceCents: 1_250);
        var order = await CreateOrderAsync();

        var response = await UsePartAsync(order.Id, part.Id, 3);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await ReadAsync<WorkOrderDto>(response);
        var line = Assert.Single(updated.Lines);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(3_750, updated.TotalCents);
        Assert.Equal(7, (await GetPartAsync(part.Id)).StockOnHand);
    }

    [Fact]
    public async Task Price_changes_do_not_rewrite_existing_lines()
    {
        var part = await CreatePartAsync(stock: 10, priceCents: 1_000);
        var order = await CreateOrderAsync();
        await UsePartAsync(order.Id, part.Id, 1);

        // Restock changes the part but the order keeps the price it was sold at.
        await Client.PostAsJsonAsync($"/api/parts/{part.Id}/stock-adjustments", new AdjustStockRequest(5));
        var reloaded = await Client.GetFromJsonAsync<WorkOrderDto>($"/api/work-orders/{order.Id}", Json);

        Assert.Equal(1_000, reloaded!.Lines.Single().UnitPriceCents);
    }

    [Fact]
    public async Task Using_more_than_the_stock_is_a_409_and_nothing_is_saved()
    {
        var part = await CreatePartAsync(stock: 2);
        var order = await CreateOrderAsync();

        var response = await UsePartAsync(order.Id, part.Id, 3);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(2, (await GetPartAsync(part.Id)).StockOnHand);
        var reloaded = await Client.GetFromJsonAsync<WorkOrderDto>($"/api/work-orders/{order.Id}", Json);
        Assert.Empty(reloaded!.Lines);
    }

    [Fact]
    public async Task Full_lifecycle_open_start_complete()
    {
        var order = await CreateOrderAsync();

        var started = await Client.PostAsync($"/api/work-orders/{order.Id}/start", null);
        Assert.Equal(WorkOrderStatus.InProgress, (await ReadAsync<WorkOrderDto>(started)).Status);

        var completed = await Client.PostAsync($"/api/work-orders/{order.Id}/complete", null);
        var done = await ReadAsync<WorkOrderDto>(completed);
        Assert.Equal(WorkOrderStatus.Completed, done.Status);
        Assert.NotNull(done.CompletedAt);
    }

    [Fact]
    public async Task Completing_an_order_that_was_not_started_is_a_409()
    {
        var order = await CreateOrderAsync();

        var response = await Client.PostAsync($"/api/work-orders/{order.Id}/complete", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Parts_cannot_be_added_to_a_completed_order()
    {
        var part = await CreatePartAsync();
        var order = await CreateOrderAsync();
        await Client.PostAsync($"/api/work-orders/{order.Id}/start", null);
        await Client.PostAsync($"/api/work-orders/{order.Id}/complete", null);

        var response = await UsePartAsync(order.Id, part.Id, 1);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(10, (await GetPartAsync(part.Id)).StockOnHand);
    }

    [Fact]
    public async Task Cancelling_returns_the_stock()
    {
        var part = await CreatePartAsync(stock: 10);
        var order = await CreateOrderAsync();
        await UsePartAsync(order.Id, part.Id, 4);
        Assert.Equal(6, (await GetPartAsync(part.Id)).StockOnHand);

        var response = await Client.PostAsync($"/api/work-orders/{order.Id}/cancel", null);

        Assert.Equal(WorkOrderStatus.Cancelled, (await ReadAsync<WorkOrderDto>(response)).Status);
        Assert.Equal(10, (await GetPartAsync(part.Id)).StockOnHand);
    }

    [Fact]
    public async Task Cancelling_twice_does_not_return_stock_twice()
    {
        var part = await CreatePartAsync(stock: 10);
        var order = await CreateOrderAsync();
        await UsePartAsync(order.Id, part.Id, 4);
        await Client.PostAsync($"/api/work-orders/{order.Id}/cancel", null);

        var second = await Client.PostAsync($"/api/work-orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(10, (await GetPartAsync(part.Id)).StockOnHand);
    }

    [Fact]
    public async Task Unknown_order_or_part_is_a_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/work-orders/999999")).StatusCode);

        var order = await CreateOrderAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await UsePartAsync(order.Id, 999999, 1)).StatusCode);
    }

    [Fact]
    public async Task List_can_be_filtered_by_status()
    {
        var started = await CreateOrderAsync();
        await Client.PostAsync($"/api/work-orders/{started.Id}/start", null);
        var open = await CreateOrderAsync();

        var inProgress = await Client.GetFromJsonAsync<List<WorkOrderDto>>("/api/work-orders?status=InProgress", Json);

        Assert.Contains(inProgress!, o => o.Id == started.Id);
        Assert.DoesNotContain(inProgress!, o => o.Id == open.Id);
        Assert.All(inProgress!, o => Assert.Equal(WorkOrderStatus.InProgress, o.Status));
    }

    [Fact]
    public async Task Two_orders_racing_for_the_last_unit_cannot_both_win()
    {
        var part = await CreatePartAsync(stock: 1);
        var first = await CreateOrderAsync();
        var second = await CreateOrderAsync();

        var responses = await Task.WhenAll(
            UsePartAsync(first.Id, part.Id, 1),
            UsePartAsync(second.Id, part.Id, 1));

        // Depending on timing the loser sees "no stock left" or a lost optimistic-concurrency race.
        // Both are 409, and stock must never be negative or double-sold.
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, (await GetPartAsync(part.Id)).StockOnHand);
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using WorkshopDesk.Application;

namespace WorkshopDesk.IntegrationTests;

public class PartsApiTests : ApiTestBase
{
    public PartsApiTests(WorkshopApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        var response = await Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Create_returns_201_with_location_and_the_part_can_be_read_back()
    {
        var sku = UniqueSku();

        var response = await Client.PostAsJsonAsync("/api/parts", new CreatePartRequest(sku.ToLowerInvariant(), "Oil filter", 12, 845));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await ReadAsync<PartDto>(response);
        Assert.Equal(sku.ToUpperInvariant(), created.Sku);

        var fetched = await GetPartAsync(created.Id);
        Assert.Equal(12, fetched.StockOnHand);
        Assert.Equal(845, fetched.UnitPriceCents);
    }

    [Fact]
    public async Task Duplicate_sku_is_a_409_problem()
    {
        var part = await CreatePartAsync();

        var response = await Client.PostAsJsonAsync("/api/parts", new CreatePartRequest(part.Sku, "Another", 1, 1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadAsync<ProblemDetails>(response);
        Assert.Equal("Conflict", problem.Title);
    }

    [Fact]
    public async Task Invalid_body_is_a_400_validation_problem()
    {
        var response = await Client.PostAsJsonAsync("/api/parts", new CreatePartRequest("", "x", -5, -1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("errors", body);
    }

    [Fact]
    public async Task Unknown_part_is_a_404_problem()
    {
        var response = await Client.GetAsync("/api/parts/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadAsync<ProblemDetails>(response);
        Assert.Equal("Not found", problem.Title);
    }

    [Fact]
    public async Task Stock_adjustment_adds_and_removes_but_never_goes_negative()
    {
        var part = await CreatePartAsync(stock: 5);

        var add = await Client.PostAsJsonAsync($"/api/parts/{part.Id}/stock-adjustments", new AdjustStockRequest(+3));
        Assert.Equal(8, (await ReadAsync<PartDto>(add)).StockOnHand);

        var tooMuch = await Client.PostAsJsonAsync($"/api/parts/{part.Id}/stock-adjustments", new AdjustStockRequest(-9));
        Assert.Equal(HttpStatusCode.Conflict, tooMuch.StatusCode);

        Assert.Equal(8, (await GetPartAsync(part.Id)).StockOnHand);
    }

    [Fact]
    public async Task List_is_ordered_by_sku()
    {
        await CreatePartAsync();
        await CreatePartAsync();

        var parts = await Client.GetFromJsonAsync<List<PartDto>>("/api/parts", Json);

        Assert.NotNull(parts);
        Assert.True(parts!.Count >= 2);
        Assert.Equal(parts.Select(p => p.Sku).OrderBy(s => s, StringComparer.Ordinal), parts.Select(p => p.Sku));
    }
}

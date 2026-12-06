using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using WorkshopDesk.Application;

namespace WorkshopDesk.IntegrationTests;

public abstract class ApiTestBase : IClassFixture<WorkshopApiFactory>
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected ApiTestBase(WorkshopApiFactory factory) => Client = factory.CreateClient();

    protected HttpClient Client { get; }

    // Every test creates its own SKU, so tests can share a database without interfering.
    protected static string UniqueSku() => $"T-{Guid.NewGuid():N}"[..14];

    protected async Task<PartDto> CreatePartAsync(int stock = 10, long priceCents = 1_000)
    {
        var response = await Client.PostAsJsonAsync("/api/parts", new CreatePartRequest(UniqueSku(), "Test part", stock, priceCents));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PartDto>(Json))!;
    }

    protected async Task<WorkOrderDto> CreateOrderAsync()
    {
        var response = await Client.PostAsJsonAsync("/api/work-orders", new CreateWorkOrderRequest("Test customer", "Test job"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<WorkOrderDto>(Json))!;
    }

    protected Task<HttpResponseMessage> UsePartAsync(int orderId, int partId, int quantity) =>
        Client.PostAsJsonAsync($"/api/work-orders/{orderId}/parts", new UsePartRequest(partId, quantity));

    protected async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected Task<PartDto> GetPartAsync(int id) => Client.GetFromJsonAsync<PartDto>($"/api/parts/{id}", Json)!;
}

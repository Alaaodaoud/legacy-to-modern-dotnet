using System.ComponentModel.DataAnnotations;
using WorkshopDesk.Domain;

namespace WorkshopDesk.Application;

public sealed record CreatePartRequest(
    [Required, StringLength(40, MinimumLength = 2)] string Sku,
    [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Range(0, 1_000_000)] int StockOnHand,
    [Range(0, 100_000_000)] long UnitPriceCents);

public sealed record AdjustStockRequest(
    [Range(-1_000_000, 1_000_000)] int Delta);

public sealed record PartDto(int Id, string Sku, string Name, int StockOnHand, long UnitPriceCents);

public sealed record CreateWorkOrderRequest(
    [Required, StringLength(120, MinimumLength = 2)] string CustomerName,
    [Required, StringLength(500, MinimumLength = 2)] string Description);

public sealed record UsePartRequest(
    [Range(1, int.MaxValue)] int PartId,
    [Range(1, 100_000)] int Quantity);

public sealed record WorkOrderLineDto(int PartId, string Sku, string PartName, int Quantity, long UnitPriceCents, long TotalCents);

public sealed record WorkOrderDto(
    int Id,
    string CustomerName,
    string Description,
    WorkOrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    long TotalCents,
    IReadOnlyList<WorkOrderLineDto> Lines);

internal static class Mapping
{
    public static PartDto ToDto(this Part part) =>
        new(part.Id, part.Sku, part.Name, part.StockOnHand, part.UnitPriceCents);

    public static WorkOrderDto ToDto(this WorkOrder order) =>
        new(
            order.Id,
            order.CustomerName,
            order.Description,
            order.Status,
            order.CreatedAt,
            order.CompletedAt,
            order.TotalCents,
            order.Lines
                .Select(line => new WorkOrderLineDto(line.PartId, line.Sku, line.PartName, line.Quantity, line.UnitPriceCents, line.TotalCents))
                .ToList());
}

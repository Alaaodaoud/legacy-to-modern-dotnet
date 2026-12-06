using Microsoft.AspNetCore.Mvc;
using WorkshopDesk.Application;
using WorkshopDesk.Domain;

namespace WorkshopDesk.Api.Controllers;

/// <summary>Repair jobs: open, work on, complete or cancel.</summary>
[ApiController]
[Route("api/work-orders")]
[Produces("application/json")]
public sealed class WorkOrdersController : ControllerBase
{
    private readonly WorkOrderService _orders;

    public WorkOrdersController(WorkOrderService orders) => _orders = orders;

    /// <summary>Lists work orders, newest first. Optionally filter by status.</summary>
    [HttpGet]
    public Task<IReadOnlyList<WorkOrderDto>> List([FromQuery] WorkOrderStatus? status, CancellationToken cancellationToken) =>
        _orders.ListAsync(status, cancellationToken);

    /// <summary>Gets one work order with its part lines and total.</summary>
    [HttpGet("{id:int}", Name = "GetWorkOrder")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<WorkOrderDto> Get(int id, CancellationToken cancellationToken) => _orders.GetAsync(id, cancellationToken);

    /// <summary>Opens a new work order.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(WorkOrderDto), StatusCodes.Status201Created)]
    public async Task<CreatedAtRouteResult> Create(CreateWorkOrderRequest request, CancellationToken cancellationToken)
    {
        var created = await _orders.CreateAsync(request, cancellationToken);
        return CreatedAtRoute("GetWorkOrder", new { id = created.Id }, created);
    }

    /// <summary>Uses a part on the order. Removes the stock and records the price at that moment.</summary>
    [HttpPost("{id:int}/parts")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<WorkOrderDto> UsePart(int id, UsePartRequest request, CancellationToken cancellationToken) =>
        _orders.UsePartAsync(id, request, cancellationToken);

    /// <summary>Open → InProgress.</summary>
    [HttpPost("{id:int}/start")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<WorkOrderDto> Start(int id, CancellationToken cancellationToken) => _orders.StartAsync(id, cancellationToken);

    /// <summary>InProgress → Completed.</summary>
    [HttpPost("{id:int}/complete")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<WorkOrderDto> Complete(int id, CancellationToken cancellationToken) => _orders.CompleteAsync(id, cancellationToken);

    /// <summary>Cancels the order and returns the parts it used to stock.</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<WorkOrderDto> Cancel(int id, CancellationToken cancellationToken) => _orders.CancelAsync(id, cancellationToken);
}

using Microsoft.AspNetCore.Mvc;
using WorkshopDesk.Application;

namespace WorkshopDesk.Api.Controllers;

/// <summary>Stocked parts and their quantities.</summary>
[ApiController]
[Route("api/parts")]
[Produces("application/json")]
public sealed class PartsController : ControllerBase
{
    private readonly PartService _parts;

    public PartsController(PartService parts) => _parts = parts;

    /// <summary>Lists every part, ordered by SKU.</summary>
    [HttpGet]
    public Task<IReadOnlyList<PartDto>> List(CancellationToken cancellationToken) => _parts.ListAsync(cancellationToken);

    /// <summary>Gets one part.</summary>
    [HttpGet("{id:int}", Name = "GetPart")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<PartDto> Get(int id, CancellationToken cancellationToken) => _parts.GetAsync(id, cancellationToken);

    /// <summary>Adds a new part. The SKU must be unique.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PartDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<CreatedAtRouteResult> Create(CreatePartRequest request, CancellationToken cancellationToken)
    {
        var created = await _parts.CreateAsync(request, cancellationToken);
        return CreatedAtRoute("GetPart", new { id = created.Id }, created);
    }

    /// <summary>Adds (positive delta) or removes (negative delta) stock. Stock never goes below zero.</summary>
    [HttpPost("{id:int}/stock-adjustments")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<PartDto> AdjustStock(int id, AdjustStockRequest request, CancellationToken cancellationToken) =>
        _parts.AdjustStockAsync(id, request, cancellationToken);
}

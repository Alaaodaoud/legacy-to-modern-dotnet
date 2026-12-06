using WorkshopDesk.Domain;

namespace WorkshopDesk.Application;

public sealed class PartService
{
    private readonly IPartRepository _parts;
    private readonly IUnitOfWork _unitOfWork;

    public PartService(IPartRepository parts, IUnitOfWork unitOfWork)
    {
        _parts = parts;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PartDto>> ListAsync(CancellationToken cancellationToken)
    {
        var parts = await _parts.ListAsync(cancellationToken);
        return parts.Select(part => part.ToDto()).ToList();
    }

    public async Task<PartDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var part = await _parts.FindAsync(id, cancellationToken) ?? throw new NotFoundException("Part", id);
        return part.ToDto();
    }

    public async Task<PartDto> CreateAsync(CreatePartRequest request, CancellationToken cancellationToken)
    {
        var part = new Part(request.Sku, request.Name, request.StockOnHand, request.UnitPriceCents);
        if (await _parts.SkuExistsAsync(part.Sku, cancellationToken))
        {
            throw new DuplicateSkuException(part.Sku);
        }

        _parts.Add(part);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return part.ToDto();
    }

    public async Task<PartDto> AdjustStockAsync(int id, AdjustStockRequest request, CancellationToken cancellationToken)
    {
        var part = await _parts.FindAsync(id, cancellationToken) ?? throw new NotFoundException("Part", id);
        part.AdjustStock(request.Delta);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return part.ToDto();
    }
}

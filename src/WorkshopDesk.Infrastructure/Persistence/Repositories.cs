using Microsoft.EntityFrameworkCore;
using WorkshopDesk.Application;
using WorkshopDesk.Domain;

namespace WorkshopDesk.Infrastructure.Persistence;

internal sealed class PartRepository : IPartRepository
{
    private readonly WorkshopDbContext _db;

    public PartRepository(WorkshopDbContext db) => _db = db;

    public Task<Part?> FindAsync(int id, CancellationToken cancellationToken) =>
        _db.Parts.FirstOrDefaultAsync(part => part.Id == id, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken) =>
        _db.Parts.AnyAsync(part => part.Sku == sku, cancellationToken);

    public async Task<IReadOnlyList<Part>> ListAsync(CancellationToken cancellationToken) =>
        await _db.Parts.AsNoTracking().OrderBy(part => part.Sku).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, Part>> FindManyAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.Distinct().ToList();
        return await _db.Parts.Where(part => wanted.Contains(part.Id)).ToDictionaryAsync(part => part.Id, cancellationToken);
    }

    public void Add(Part part) => _db.Parts.Add(part);
}

internal sealed class WorkOrderRepository : IWorkOrderRepository
{
    private readonly WorkshopDbContext _db;

    public WorkOrderRepository(WorkshopDbContext db) => _db = db;

    public Task<WorkOrder?> FindAsync(int id, CancellationToken cancellationToken) =>
        _db.WorkOrders.Include(order => order.Lines).FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public async Task<IReadOnlyList<WorkOrder>> ListAsync(WorkOrderStatus? status, CancellationToken cancellationToken)
    {
        var query = _db.WorkOrders.AsNoTracking().Include(order => order.Lines).AsQueryable();
        if (status is not null)
        {
            query = query.Where(order => order.Status == status);
        }

        // SQLite cannot ORDER BY a DateTimeOffset, so order by the key, which grows with creation time.
        return await query.OrderByDescending(order => order.Id).ToListAsync(cancellationToken);
    }

    public void Add(WorkOrder order) => _db.WorkOrders.Add(order);
}

internal sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly WorkshopDbContext _db;

    public EfUnitOfWork(WorkshopDbContext db) => _db = db;

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }
    }
}

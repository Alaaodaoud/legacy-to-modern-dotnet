using WorkshopDesk.Domain;

namespace WorkshopDesk.Application;

// The Application layer owns these interfaces. Infrastructure implements them.
// That keeps EF Core out of the business logic and lets the services be reasoned about on their own.

public interface IPartRepository
{
    Task<Part?> FindAsync(int id, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken);
    Task<IReadOnlyList<Part>> ListAsync(CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<int, Part>> FindManyAsync(IEnumerable<int> ids, CancellationToken cancellationToken);
    void Add(Part part);
}

public interface IWorkOrderRepository
{
    Task<WorkOrder?> FindAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<WorkOrder>> ListAsync(WorkOrderStatus? status, CancellationToken cancellationToken);
    void Add(WorkOrder order);
}

public interface IUnitOfWork
{
    /// <summary>Saves everything in one database transaction. Throws <see cref="ConcurrencyConflictException"/> on a lost race.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

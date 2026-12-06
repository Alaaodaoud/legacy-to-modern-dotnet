using WorkshopDesk.Domain;

namespace WorkshopDesk.Application;

public sealed class WorkOrderService
{
    private readonly IWorkOrderRepository _orders;
    private readonly IPartRepository _parts;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _time;

    public WorkOrderService(IWorkOrderRepository orders, IPartRepository parts, IUnitOfWork unitOfWork, TimeProvider time)
    {
        _orders = orders;
        _parts = parts;
        _unitOfWork = unitOfWork;
        _time = time;
    }

    public async Task<IReadOnlyList<WorkOrderDto>> ListAsync(WorkOrderStatus? status, CancellationToken cancellationToken)
    {
        var orders = await _orders.ListAsync(status, cancellationToken);
        return orders.Select(order => order.ToDto()).ToList();
    }

    public async Task<WorkOrderDto> GetAsync(int id, CancellationToken cancellationToken) =>
        (await LoadAsync(id, cancellationToken)).ToDto();

    public async Task<WorkOrderDto> CreateAsync(CreateWorkOrderRequest request, CancellationToken cancellationToken)
    {
        var order = new WorkOrder(request.CustomerName, request.Description, _time.GetUtcNow());
        _orders.Add(order);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    public async Task<WorkOrderDto> UsePartAsync(int id, UsePartRequest request, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(id, cancellationToken);
        var part = await _parts.FindAsync(request.PartId, cancellationToken) ?? throw new NotFoundException("Part", request.PartId);

        // The line and the stock change are saved together or not at all.
        order.UsePart(part, request.Quantity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    public async Task<WorkOrderDto> StartAsync(int id, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(id, cancellationToken);
        order.Start();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    public async Task<WorkOrderDto> CompleteAsync(int id, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(id, cancellationToken);
        order.Complete(_time.GetUtcNow());
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    public async Task<WorkOrderDto> CancelAsync(int id, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(id, cancellationToken);
        var parts = await _parts.FindManyAsync(order.Lines.Select(line => line.PartId), cancellationToken);
        order.Cancel(parts);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    private async Task<WorkOrder> LoadAsync(int id, CancellationToken cancellationToken) =>
        await _orders.FindAsync(id, cancellationToken) ?? throw new NotFoundException("Work order", id);
}

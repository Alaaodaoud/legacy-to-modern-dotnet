using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkshopDesk.Application;
using WorkshopDesk.Infrastructure.Persistence;

namespace WorkshopDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddWorkshopInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        services.AddDbContext<WorkshopDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IPartRepository, PartRepository>();
        services.AddScoped<IWorkOrderRepository, WorkOrderRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<PartService>();
        services.AddScoped<WorkOrderService>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}

using Microsoft.EntityFrameworkCore;
using WorkshopDesk.Domain;

namespace WorkshopDesk.Infrastructure.Persistence;

public sealed class WorkshopDbContext : DbContext
{
    public WorkshopDbContext(DbContextOptions<WorkshopDbContext> options) : base(options)
    {
    }

    public DbSet<Part> Parts => Set<Part>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Part>(part =>
        {
            part.HasKey(p => p.Id);
            part.Property(p => p.Sku).HasMaxLength(40).IsRequired();
            part.Property(p => p.Name).HasMaxLength(120).IsRequired();
            part.HasIndex(p => p.Sku).IsUnique();

            // Optimistic concurrency: the UPDATE is "WHERE Id = @id AND Version = @loadedVersion".
            // A second writer that loaded the same version updates zero rows and gets an exception.
            part.Property(p => p.Version).IsConcurrencyToken();
        });

        builder.Entity<WorkOrder>(order =>
        {
            order.HasKey(o => o.Id);
            order.Property(o => o.CustomerName).HasMaxLength(120).IsRequired();
            order.Property(o => o.Description).HasMaxLength(500).IsRequired();
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(16);
            order.Ignore(o => o.TotalCents);
            order.HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.WorkOrderId).OnDelete(DeleteBehavior.Cascade);
            order.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
            order.HasIndex(o => o.Status);
        });

        builder.Entity<WorkOrderLine>(line =>
        {
            line.HasKey(l => l.Id);
            line.Property(l => l.Sku).HasMaxLength(40).IsRequired();
            line.Property(l => l.PartName).HasMaxLength(120).IsRequired();
            line.Ignore(l => l.TotalCents);
            line.HasOne<Part>().WithMany().HasForeignKey(l => l.PartId).OnDelete(DeleteBehavior.Restrict);
            line.HasIndex(l => new { l.WorkOrderId, l.PartId }).IsUnique();
        });
    }
}

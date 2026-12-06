using Microsoft.EntityFrameworkCore;
using WorkshopDesk.Domain;

namespace WorkshopDesk.Infrastructure.Persistence;

/// <summary>Fictional sample data for local runs and screenshots. Not used in tests.</summary>
public static class DevelopmentSeed
{
    public static async Task RunAsync(WorkshopDbContext db, TimeProvider time)
    {
        if (await db.Parts.AnyAsync())
        {
            return;
        }

        var parts = new[]
        {
            new Part("BRK-PAD-F", "Front brake pad set", 24, 3_450),
            new Part("OIL-5W30-4L", "Engine oil 5W-30, 4 L", 40, 2_990),
            new Part("FLT-AIR-12", "Air filter, model 12", 15, 1_275),
            new Part("BLB-H7", "Headlight bulb H7", 60, 590),
            new Part("WPR-BLD-60", "Wiper blade, 60 cm", 8, 1_100)
        };
        db.Parts.AddRange(parts);
        await db.SaveChangesAsync();

        var now = time.GetUtcNow();
        var first = new WorkOrder("Harbor Taxi Co.", "Front brakes squeal under load. Replace pads and check discs.", now.AddDays(-2));
        first.Start();
        first.UsePart(parts[0], 1);
        first.UsePart(parts[1], 1);

        var second = new WorkOrder("Marlow Bakery", "Delivery van: service and wiper replacement.", now.AddDays(-1));
        second.UsePart(parts[4], 2);

        var third = new WorkOrder("Ines Calder", "Headlight out on the passenger side.", now);

        db.WorkOrders.AddRange(first, second, third);
        await db.SaveChangesAsync();
    }
}

using Microsoft.EntityFrameworkCore;

namespace ShiftPlanner.Data.Seeding;

public static class SeedingExtensions
{
    public static DbContextOptionsBuilder UseShiftPlannerSeeding(this DbContextOptionsBuilder options) => options
        .UseSeeding((context, _) =>
        {
            var db = (ShiftPlannerDbContext)context;
            if (!db.Employees.Any())
            {
                SeedData.Populate(db);
            }
        })
        .UseAsyncSeeding(async (context, _, ct) =>
        {
            var db = (ShiftPlannerDbContext)context;
            if (!await db.Employees.AnyAsync(ct))
            {
                await SeedData.PopulateAsync(db, ct);
            }
        });
}

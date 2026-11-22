using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;

namespace ShiftPlanner.Lab2.Ef;

public sealed class ConcurrencyDemo(IDbContextFactory<ShiftPlannerDbContext> factory)
{
    public async Task<IReadOnlyList<string>> RunAsync(int shiftId, CancellationToken ct)
    {
        var log = new List<string>();
        await using var managerA = await factory.CreateDbContextAsync(ct);
        await using var managerB = await factory.CreateDbContextAsync(ct);

        var shiftA = await managerA.Shifts.SingleAsync(s => s.Id == shiftId, ct);
        var shiftB = await managerB.Shifts.SingleAsync(s => s.Id == shiftId, ct);
        log.Add($"Обидва контексти прочитали зміну #{shiftId}: RequiredEmployees={shiftA.RequiredEmployees}, Version=0x{Convert.ToHexString(shiftA.Version)}");

        shiftA.RequiredEmployees += 1;
        shiftA.UpdatedAt = DateTime.UtcNow;
        await managerA.SaveChangesAsync(ct);
        log.Add($"Менеджер A зберіг RequiredEmployees={shiftA.RequiredEmployees}, нова Version=0x{Convert.ToHexString(shiftA.Version)}");

        shiftB.EndsAt = shiftB.EndsAt.AddHours(1);
        shiftB.UpdatedAt = DateTime.UtcNow;
        try
        {
            await managerB.SaveChangesAsync(ct);
            log.Add("Менеджер B зберіг зміни без конфлікту.");
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var entry = ex.Entries.Single();
            var databaseValues = await entry.GetDatabaseValuesAsync(ct);
            if (databaseValues is null)
            {
                log.Add("Зміну вже видалено іншим користувачем.");
                return log;
            }

            log.Add($"DbUpdateConcurrencyException: {ex.Message.Split('.')[0]}.");
            log.Add($"Значення в БД: RequiredEmployees={databaseValues[nameof(shiftB.RequiredEmployees)]}, EndsAt={databaseValues[nameof(shiftB.EndsAt)]:HH:mm}");
            log.Add($"Локальні значення менеджера B: RequiredEmployees={shiftB.RequiredEmployees}, EndsAt={shiftB.EndsAt:HH:mm}");

            await entry.ReloadAsync(ct);
            log.Add($"Стратегія «перемагає БД»: зміни B скасовано, EndsAt={shiftB.EndsAt:HH:mm}. Користувачу показано повідомлення про конфлікт.");
        }
        return log;
    }
}

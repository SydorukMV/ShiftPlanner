using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;
using ShiftPlanner.Data.Seeding;
using ShiftPlanner.Lab2.Ado;
using ShiftPlanner.Lab2.Ef;

namespace ShiftPlanner.Lab2;

public sealed class DemoRunner(
    IDbContextFactory<ShiftPlannerDbContext> factory,
    AdoEmployeeRepository employees,
    AdoUnavailabilityRepository unavailabilities,
    AdoScheduleQueries adoQueries,
    AdoSwapApprovalService swapApproval,
    EfWorkZoneService zones,
    EfShiftService shifts,
    EfSwapRequestService swapRequests,
    ScheduleTemplateService templates,
    ScheduleQueries queries,
    ConcurrencyDemo concurrency,
    SqlDiagnostics diagnostics)
{
    private readonly DateTime _week = SeedData.CurrentWeekStart();

    public async Task RunAsync(CancellationToken ct)
    {
        await InitialStateAsync(ct);
        await AdoEmployeeCrudAsync(ct);
        await AdoUnavailabilityCrudAsync(ct);
        await AdoComplexQueriesAsync(ct);
        await AdoTransactionAsync(ct);
        await EfCrudAsync(ct);
        await EfTransactionAsync(ct);
        await LinqQueriesAsync(ct);
        await ConcurrencyAsync(ct);
        await SqlLoggingAsync(ct);
    }

    private async Task InitialStateAsync(CancellationToken ct)
    {
        Header(1, "Початковий стан даних");
        await using var db = await factory.CreateDbContextAsync(ct);
        Console.WriteLine($"Поточний тиждень: {_week:dd.MM.yyyy} – {_week.AddDays(6):dd.MM.yyyy}");
        Table(["Таблиця", "Записів"],
        [
            ["Roles", (await db.Roles.CountAsync(ct)).ToString()],
            ["Qualifications", (await db.Qualifications.CountAsync(ct)).ToString()],
            ["WorkZones", (await db.WorkZones.CountAsync(ct)).ToString()],
            ["ShiftTypes", (await db.ShiftTypes.CountAsync(ct)).ToString()],
            ["Employees", (await db.Employees.CountAsync(ct)).ToString()],
            ["EmployeeQualifications", (await db.EmployeeQualifications.CountAsync(ct)).ToString()],
            ["Shifts", (await db.Shifts.CountAsync(ct)).ToString()],
            ["ShiftAssignments", (await db.ShiftAssignments.CountAsync(ct)).ToString()],
            ["Unavailabilities", (await db.Unavailabilities.CountAsync(ct)).ToString()],
            ["SwapRequests", (await db.SwapRequests.CountAsync(ct)).ToString()],
            ["StaffingRequirements", (await db.StaffingRequirements.CountAsync(ct)).ToString()]
        ]);
        var types = await db.ShiftTypes.AsNoTracking().OrderBy(t => t.Id).ToListAsync(ct);
        Console.WriteLine("Типи змін: " + string.Join("; ", types.Select(t => $"{t.Name} {t.StartTime:HH\\:mm} ({t.DurationHours} год)")));
        var zoneNames = await db.WorkZones.AsNoTracking().OrderBy(z => z.Id).Select(z => z.Name).ToListAsync(ct);
        Console.WriteLine("Робочі зони: " + string.Join("; ", zoneNames));
    }

    private async Task AdoEmployeeCrudAsync(CancellationToken ct)
    {
        Header(2, "ADO.NET: CRUD для Employees");
        var input = new EmployeeInput("E-013", "Ірина Гордієнко", "iryna.hordiienko@shift.local", 2, 168m, 32);
        var id = await employees.CreateAsync(input, ct);
        Console.WriteLine($"CREATE: додано працівника Id={id}");

        var created = await employees.GetByIdAsync(id, ct);
        Console.WriteLine($"READ:   {created}");

        var updated = await employees.UpdateAsync(id, input with { FullName = "Ірина Гордієнко-Савчук", MaxWeeklyHours = 36 }, ct);
        Console.WriteLine($"UPDATE: змінено={updated}; {await employees.GetByIdAsync(id, ct)}");

        var cashiers = await employees.SearchAsync(roleId: 1, search: "а", ct);
        Console.WriteLine($"SEARCH: касири з літерою «а» в ПІБ — {cashiers.Count}: {string.Join(", ", cashiers.Select(c => c.FullName))}");

        await Negative("CREATE з дубльованим табельним номером E-001", () => employees.CreateAsync(input with { PersonnelNumber = "E-001", Email = "x@shift.local" }, ct));
        await Negative("CREATE з неіснуючою роллю RoleId=99", () => employees.CreateAsync(input with { PersonnelNumber = "E-099", Email = "y@shift.local", RoleId = 99 }, ct));
        Console.WriteLine($"UPDATE неіснуючого Id=9999: змінено={await employees.UpdateAsync(9999, input, ct)}");
        Console.WriteLine($"DELETE Id=1 (має призначення на зміни): {await employees.DeleteAsync(1, ct)}");
        Console.WriteLine($"DELETE Id=9999: {await employees.DeleteAsync(9999, ct)}");
        Console.WriteLine($"DELETE Id={id}: {await employees.DeleteAsync(id, ct)}");
    }

    private async Task AdoUnavailabilityCrudAsync(CancellationToken ct)
    {
        Header(3, "ADO.NET: CRUD для Unavailabilities (пов'язана з Employees)");
        var start = _week.AddDays(9).AddHours(9);
        var input = new UnavailabilityInput(8, start, start.AddHours(6), "Здача іспиту");
        var id = await unavailabilities.CreateAsync(input, ct);
        Console.WriteLine($"CREATE: Id={id}");

        foreach (var row in await unavailabilities.GetByEmployeeAsync(8, ct))
        {
            Console.WriteLine($"READ:   #{row.Id} {row.EmployeeName}: {row.StartsAt:dd.MM HH:mm} – {row.EndsAt:dd.MM HH:mm}, {row.Reason}");
        }

        var updated = await unavailabilities.UpdateAsync(id, input with { EndsAt = start.AddHours(8), Reason = "Здача іспиту та дорога" }, ct);
        Console.WriteLine($"UPDATE: змінено={updated}");
        var after = (await unavailabilities.GetByEmployeeAsync(8, ct)).Single(r => r.Id == id);
        Console.WriteLine($"READ:   #{after.Id}: {after.StartsAt:dd.MM HH:mm} – {after.EndsAt:dd.MM HH:mm}, {after.Reason}");

        await Negative("CREATE з кінцем періоду раніше за початок", () => unavailabilities.CreateAsync(input with { EndsAt = start.AddHours(-1) }, ct));
        await Negative("CREATE для неіснуючого працівника", () => unavailabilities.CreateAsync(input with { EmployeeId = 9999 }, ct));
        Console.WriteLine($"DELETE Id={id}: {await unavailabilities.DeleteAsync(id, ct)}");
        Console.WriteLine($"DELETE Id={id} повторно: {await unavailabilities.DeleteAsync(id, ct)}");
    }

    private async Task AdoComplexQueriesAsync(CancellationToken ct)
    {
        Header(4, "ADO.NET: JOIN шести таблиць з фільтрами та сортуванням");
        var schedule = await adoQueries.GetScheduleAsync(_week, _week.AddDays(2), zoneId: 1, ct);
        Console.WriteLine($"Графік зони «Каса» за {_week:dd.MM} – {_week.AddDays(1):dd.MM}, рядків: {schedule.Count}");
        Table(["Зміна", "Початок", "Кінець", "Зона", "Тип", "Таб. №", "Працівник", "Роль"],
            schedule.Select(r => new[] { r.ShiftId.ToString(), r.StartsAt.ToString("dd.MM HH:mm"), r.EndsAt.ToString("HH:mm"), r.ZoneName, r.ShiftTypeName, r.PersonnelNumber, r.EmployeeName, r.RoleName }));

        Header(5, "ADO.NET: GROUP BY з агрегатами COUNT, SUM, MIN, MAX");
        var workload = await adoQueries.GetWeeklyWorkloadAsync(_week, ct);
        Table(["Таб. №", "Працівник", "Змін", "Годин", "Ліміт", "Перша зміна", "Кінець останньої"],
            workload.Select(w => new[]
            {
                w.PersonnelNumber, w.FullName, w.ShiftCount.ToString(), w.TotalHours.ToString("0.#"), w.MaxWeeklyHours.ToString(),
                w.FirstShiftStart?.ToString("dd.MM HH:mm") ?? "—", w.LastShiftEnd?.ToString("dd.MM HH:mm") ?? "—"
            }));
    }

    private async Task AdoTransactionAsync(CancellationToken ct)
    {
        Header(6, "ADO.NET: транзакція погодження обміну (SwapRequests, ShiftAssignments, Shifts)");
        await PrintRequestsAsync(ct);

        Console.WriteLine("Погодження запиту #1 (коректна передача зміни):");
        await swapApproval.ApproveAsync(1, ct);
        Console.WriteLine("  COMMIT виконано.");
        await PrintRequestStateAsync(1, ct);

        Console.WriteLine("Погодження запиту #2 (працівник уже має зміну в той самий день):");
        await PrintRequestStateAsync(2, ct);
        await Negative("  ApproveAsync(2)", () => swapApproval.ApproveAsync(2, ct));
        Console.WriteLine("  ROLLBACK виконано, стан після відкату:");
        await PrintRequestStateAsync(2, ct);

        await Negative("Повторне погодження запиту #1", () => swapApproval.ApproveAsync(1, ct));
    }

    private async Task EfCrudAsync(CancellationToken ct)
    {
        Header(7, "EF Core: CRUD для WorkZones, Shifts, SwapRequests");
        var zoneId = await zones.CreateAsync("Пункт видачі", "Видача інтернет-замовлень", ct);
        Console.WriteLine($"WorkZone CREATE: Id={zoneId}");
        Console.WriteLine($"WorkZone UPDATE: {await zones.UpdateAsync(zoneId, "Пункт видачі замовлень", "Видача та повернення інтернет-замовлень", ct)}");
        Console.WriteLine("WorkZone READ:   " + string.Join("; ", (await zones.GetAllAsync(ct)).Select(z => $"#{z.Id} {z.Name}")));
        await Negative("WorkZone CREATE з дубльованою назвою «Каса»", () => zones.CreateAsync("Каса", null, ct));
        Console.WriteLine($"WorkZone DELETE #1 (є зміни, DeleteBehavior.Restrict): {await zones.DeleteAsync(1, ct)}");

        var start = _week.AddDays(14).AddHours(6);
        var shiftId = await shifts.CreateAsync(new ShiftInput(zoneId, 1, start, 1, ShiftStatus.Draft), ct);
        var shift = await shifts.GetAsync(shiftId, ct);
        Console.WriteLine($"Shift CREATE/READ: #{shift!.Id} {shift.WorkZone!.Name}, {shift.ShiftType!.Name}, {shift.StartsAt:dd.MM HH:mm}–{shift.EndsAt:HH:mm}, потрібно {shift.RequiredEmployees}, {shift.Status}");
        await shifts.UpdateAsync(shiftId, new ShiftInput(zoneId, 2, start.AddHours(8), 2, ShiftStatus.Published), shift.Version, ct);
        shift = await shifts.GetAsync(shiftId, ct);
        Console.WriteLine($"Shift UPDATE:      #{shift!.Id} {shift.ShiftType!.Name}, {shift.StartsAt:dd.MM HH:mm}–{shift.EndsAt:HH:mm}, потрібно {shift.RequiredEmployees}, {shift.Status}");
        await Negative("Shift CREATE з неіснуючим типом зміни", () => shifts.CreateAsync(new ShiftInput(zoneId, 99, start, 1, ShiftStatus.Draft), ct));
        Console.WriteLine($"Shift DELETE #{shiftId}: {await shifts.DeleteAsync(shiftId, ct)}");
        Console.WriteLine($"WorkZone DELETE #{zoneId}: {await zones.DeleteAsync(zoneId, ct)}");

        await using var db = await factory.CreateDbContextAsync(ct);
        var assignment = await db.ShiftAssignments.AsNoTracking()
            .Where(a => a.Shift!.WorkZoneId == 3 && a.Shift.StartsAt >= _week.AddDays(5))
            .OrderBy(a => a.Shift!.StartsAt)
            .FirstAsync(ct);
        var otherStockKeeper = await db.Employees.Where(e => e.RoleId == 3 && e.Id != assignment.EmployeeId).Select(e => e.Id).FirstAsync(ct);
        var requestId = await swapRequests.CreateAsync(new SwapRequestInput(SwapRequestType.Transfer, assignment.ShiftId, assignment.EmployeeId, otherStockKeeper, null, "Прошу передати зміну"), ct);
        Console.WriteLine($"SwapRequest CREATE: Id={requestId}");
        Console.WriteLine($"SwapRequest UPDATE: {await swapRequests.UpdateCommentAsync(requestId, "Прошу передати зміну: сімейні обставини", ct)}");
        foreach (var r in await swapRequests.GetByStatusAsync(SwapRequestStatus.Pending, ct))
        {
            Console.WriteLine($"SwapRequest READ:   #{r.Id} {r.Type} зміна #{r.ShiftId}: {r.FromEmployee!.FullName} → {r.ToEmployee!.FullName}, «{r.Comment}»");
        }
        await Negative("SwapRequest CREATE від працівника, не призначеного на зміну", () => swapRequests.CreateAsync(new SwapRequestInput(SwapRequestType.Transfer, assignment.ShiftId, otherStockKeeper, assignment.EmployeeId, null, null), ct));
        await Negative("SwapRequest DELETE погодженого запиту #1", () => swapRequests.DeleteAsync(1, ct));
        Console.WriteLine($"SwapRequest DELETE #{requestId}: {await swapRequests.DeleteAsync(requestId, ct)}");
    }

    private async Task EfTransactionAsync(CancellationToken ct)
    {
        Header(8, "EF Core: копіювання тижневого графіка (entity graph + ExecuteDelete у транзакції)");
        var target = _week.AddDays(7);
        Console.WriteLine($"Чернеток у тижні {target:dd.MM}: {await CountDraftsAsync(target, ct)}");
        var result = await templates.CopyWeekAsync(_week, target, ct);
        Console.WriteLine($"COMMIT: створено змін {result.CreatedShifts}, призначень {result.CreatedAssignments}, пропущено через недоступність {result.SkippedAssignments}, видалено порожніх чернеток {result.DeletedDrafts}");

        var extraId = await shifts.CreateAsync(new ShiftInput(3, 1, target.AddHours(6), 1, ShiftStatus.Draft), ct);
        Console.WriteLine($"Додано порожню чернетку #{extraId}. Чернеток без призначень: {await CountEmptyDraftsAsync(target, ct)}");
        await Negative("Повторне копіювання в той самий тиждень", () => templates.CopyWeekAsync(_week, target, ct));
        Console.WriteLine($"ROLLBACK: ExecuteDelete скасовано, чернеток без призначень: {await CountEmptyDraftsAsync(target, ct)}, чернетка #{extraId} існує: {await shifts.GetAsync(extraId, ct) is not null}");
    }

    private async Task LinqQueriesAsync(CancellationToken ct)
    {
        Header(9, "EF Core: LINQ-запити");
        var filtered = await queries.FindShiftsAsync(2, _week, _week.AddDays(7), ShiftStatus.Published, ct);
        Console.WriteLine($"1) Фільтрація (зона=2, тиждень {_week:dd.MM}, статус=Published), AsNoTracking: {filtered.Count} змін");
        foreach (var s in filtered.Take(4))
        {
            Console.WriteLine($"   #{s.Id} {s.WorkZone!.Name} {s.ShiftType!.Name} {s.StartsAt:ddd dd.MM HH:mm}");
        }

        var sorted = await queries.GetEmployeesSortedAsync(ct);
        Console.WriteLine("2) Сортування (роль ↑, ставка ↓, ПІБ ↑), AsNoTracking:");
        foreach (var e in sorted.Take(6))
        {
            Console.WriteLine($"   {e.Role!.Name,-22} {e.HourlyRate,7:0.00} {e.FullName}");
        }

        var open = await queries.GetOpenShiftsAsync(_week, _week.AddDays(14), ct);
        Console.WriteLine($"3) DTO-проєкція: незакриті зміни (дефіцит працівників), всього {open.Count}:");
        Table(["Зміна", "Зона", "Тип", "Початок", "Потрібно", "Призначено", "Бракує"],
            open.Take(8).Select(o => new[] { o.ShiftId.ToString(), o.Zone, o.ShiftType, o.StartsAt.ToString("dd.MM HH:mm"), o.Required.ToString(), o.Assigned.ToString(), o.Missing.ToString() }));

        var profile = await queries.GetEmployeeProfileAsync(6, ct);
        Console.WriteLine($"4) Пов'язані дані (Include/ThenInclude): {profile!.FullName}, {profile.Role!.Name}, кваліфікації: {string.Join(", ", profile.Qualifications.Select(q => $"{q.Qualification!.Name} ({q.ObtainedOn:dd.MM.yyyy})"))}");

        var load = await queries.GetWeeklyLoadAsync(_week, _week.AddDays(14), ct);
        Console.WriteLine("5) GroupBy: сумарне навантаження працівників по тижнях:");
        Table(["Тиждень", "Працівник", "Змін", "Годин", "Перша зміна"],
            load.Where(l => l.EmployeeId <= 4).Select(l => new[]
            {
                ScheduleQueries.WeekBase.AddDays(l.WeekIndex * 7).ToString("dd.MM"), l.FullName, l.ShiftCount.ToString(), (l.TotalMinutes / 60.0).ToString("0.#"), l.FirstShift.ToString("dd.MM HH:mm")
            }));

        Console.WriteLine("6) Пагінація (розмір сторінки 5):");
        for (var page = 1; page <= 3; page++)
        {
            var result = await queries.GetEmployeesPageAsync(page, 5, ct);
            Console.WriteLine($"   Сторінка {result.Page}/{result.TotalPages} (усього {result.TotalCount}): {string.Join(", ", result.Items.Select(i => i.PersonnelNumber + " " + i.FullName))}");
        }
    }

    private async Task ConcurrencyAsync(CancellationToken ct)
    {
        Header(10, "EF Core: оптимістична конкуренція (rowversion)");
        foreach (var line in await concurrency.RunAsync(3, ct))
        {
            Console.WriteLine(line);
        }
    }

    private async Task SqlLoggingAsync(CancellationToken ct)
    {
        Header(11, "EF Core: SQL, сформований ORM (ToQueryString) та перевірка N+1");
        await using var db = diagnostics.CreateLoggedContext();
        Console.WriteLine("-- FilterShifts (zone=2, status=Published)");
        Console.WriteLine(ScheduleQueries.FilterShifts(db, 2, _week, _week.AddDays(7), ShiftStatus.Published).ToQueryString());
        Console.WriteLine();
        Console.WriteLine("-- OpenShifts");
        Console.WriteLine(ScheduleQueries.OpenShifts(db, _week, _week.AddDays(14)).ToQueryString());
        Console.WriteLine();
        Console.WriteLine("-- WeeklyLoad");
        Console.WriteLine(ScheduleQueries.WeeklyLoad(db, _week, _week.AddDays(14)).ToQueryString());
        Console.WriteLine();

        diagnostics.Reset();
        var withQualifications = await db.Employees.AsNoTracking()
            .Include(e => e.Qualifications).ThenInclude(q => q.Qualification)
            .ToListAsync(ct);
        var qualificationsCount = withQualifications.Sum(e => e.Qualifications.Count);
        Console.WriteLine($"Include: {withQualifications.Count} працівників і {qualificationsCount} кваліфікацій завантажено за {diagnostics.ExecutedCommands} SQL-команду");

        diagnostics.Reset();
        var openShifts = await ScheduleQueries.OpenShifts(db, _week, _week.AddDays(14)).ToListAsync(ct);
        Console.WriteLine($"Проєкція OpenShifts: {openShifts.Count} рядків за {diagnostics.ExecutedCommands} SQL-команду (кількість призначень рахує підзапит)");
        Console.WriteLine("Журнал LogTo (RelationalEventId.CommandExecuted):");
        Console.WriteLine(diagnostics.Log.Last().Trim());
    }

    private async Task PrintRequestsAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var rows = await db.SwapRequests.AsNoTracking()
            .OrderBy(r => r.Id)
            .Select(r => new[]
            {
                r.Id.ToString(), r.Type.ToString(), r.Status.ToString(), r.ShiftId.ToString(),
                r.Shift!.StartsAt.ToString("dd.MM HH:mm"), r.FromEmployee!.FullName, r.ToEmployee!.FullName
            })
            .ToListAsync(ct);
        Table(["Запит", "Тип", "Статус", "Зміна", "Початок", "Від кого", "Кому"], rows);
    }

    private async Task PrintRequestStateAsync(int requestId, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var request = await db.SwapRequests.AsNoTracking().SingleAsync(r => r.Id == requestId, ct);
        var staff = await db.ShiftAssignments.AsNoTracking()
            .Where(a => a.ShiftId == request.ShiftId)
            .Select(a => a.Employee!.FullName)
            .ToListAsync(ct);
        var shift = await db.Shifts.AsNoTracking().SingleAsync(s => s.Id == request.ShiftId, ct);
        Console.WriteLine($"  Запит #{requestId}: {request.Status}; зміна #{shift.Id} ({shift.StartsAt:dd.MM HH:mm}) — {string.Join(", ", staff)}; UpdatedAt={shift.UpdatedAt:HH:mm:ss}");
    }

    private async Task<int> CountDraftsAsync(DateTime weekStart, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Shifts.CountAsync(s => s.StartsAt >= weekStart && s.StartsAt < weekStart.AddDays(7) && s.Status == ShiftStatus.Draft, ct);
    }

    private async Task<int> CountEmptyDraftsAsync(DateTime weekStart, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Shifts.CountAsync(s => s.StartsAt >= weekStart && s.StartsAt < weekStart.AddDays(7) && s.Status == ShiftStatus.Draft && !s.Assignments.Any(), ct);
    }

    private static async Task Negative(string title, Func<Task> action)
    {
        try
        {
            await action();
            Console.WriteLine($"{title}: помилки не виникло");
        }
        catch (Exception ex) when (ex is DataConflictException or BusinessRuleException)
        {
            Console.WriteLine($"{title}: {ex.GetType().Name} — {ex.Message}");
        }
    }

    private static void Header(int number, string title)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {number}. {title} ===");
    }

    private static void Table(string[] headers, IEnumerable<string[]> rows)
    {
        var data = rows.ToList();
        var widths = headers.Select((h, i) => Math.Max(h.Length, data.Count == 0 ? 0 : data.Max(r => r[i].Length))).ToArray();
        Console.WriteLine(string.Join(" | ", headers.Select((h, i) => h.PadRight(widths[i]))));
        Console.WriteLine(string.Join("-+-", widths.Select(w => new string('-', w))));
        foreach (var row in data)
        {
            Console.WriteLine(string.Join(" | ", row.Select((c, i) => c.PadRight(widths[i]))));
        }
    }
}

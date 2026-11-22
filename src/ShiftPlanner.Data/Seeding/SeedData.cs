using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Seeding;

public static class SeedData
{
    private const int MaxShiftsPerWeek = 4;

    public static DateTime CurrentWeekStart() => SchedulingRules.WeekStart(DateTime.Today);

    public static IReadOnlyList<Employee> Employees() =>
    [
        Create("E-001", "Олена Коваль", "olena.koval@shift.local", 1, 180m, [1, 4]),
        Create("E-002", "Ігор Мельник", "ihor.melnyk@shift.local", 1, 175m, [1]),
        Create("E-003", "Наталія Бондар", "nataliia.bondar@shift.local", 1, 175m, [1, 3]),
        Create("E-004", "Андрій Шевчук", "andrii.shevchuk@shift.local", 1, 180m, [1]),
        Create("E-005", "Марта Ткачук", "marta.tkachuk@shift.local", 1, 170m, [1, 4]),
        Create("E-006", "Василь Кравець", "vasyl.kravets@shift.local", 4, 230m, [1, 3]),
        Create("E-007", "Софія Олійник", "sofiia.oliinyk@shift.local", 2, 165m, [4]),
        Create("E-008", "Дмитро Поліщук", "dmytro.polishchuk@shift.local", 2, 165m, []),
        Create("E-009", "Юлія Савчук", "yuliia.savchuk@shift.local", 2, 170m, [3]),
        Create("E-010", "Тарас Лисенко", "taras.lysenko@shift.local", 4, 235m, [3, 4]),
        Create("E-011", "Роман Гнатюк", "roman.hnatiuk@shift.local", 3, 190m, [2, 3]),
        Create("E-012", "Оксана Марченко", "oksana.marchenko@shift.local", 3, 185m, [2])
    ];

    public static void Populate(ShiftPlannerDbContext db)
    {
        Stage(db);
        db.SaveChanges();
    }

    public static async Task PopulateAsync(ShiftPlannerDbContext db, CancellationToken ct)
    {
        Stage(db);
        await db.SaveChangesAsync(ct);
    }

    private static void Stage(ShiftPlannerDbContext db)
    {
        var weekStart = CurrentWeekStart();
        var employees = Employees();
        var byNumber = employees.ToDictionary(e => e.PersonnelNumber);
        var unavailabilities = Unavailabilities(byNumber, weekStart);
        var shifts = Shifts(byNumber, unavailabilities, weekStart);

        db.Employees.AddRange(employees);
        db.Unavailabilities.AddRange(unavailabilities);
        db.Shifts.AddRange(shifts);
        db.SwapRequests.AddRange(SwapRequests(byNumber, shifts, weekStart));
    }

    private static Employee Create(string number, string name, string email, int roleId, decimal rate, int[] qualifications)
    {
        var employee = new Employee
        {
            PersonnelNumber = number,
            FullName = name,
            Email = email,
            RoleId = roleId,
            HourlyRate = rate,
            MaxWeeklyHours = 40
        };
        foreach (var qualificationId in qualifications)
        {
            employee.Qualifications.Add(new EmployeeQualification
            {
                QualificationId = qualificationId,
                ObtainedOn = new DateOnly(2024, 1, 15).AddMonths(qualificationId * 3)
            });
        }
        return employee;
    }

    private static List<Unavailability> Unavailabilities(Dictionary<string, Employee> e, DateTime weekStart) =>
    [
        new() { Employee = e["E-005"], StartsAt = weekStart.AddDays(3).AddHours(8), EndsAt = weekStart.AddDays(3).AddHours(23), Reason = "Візит до лікаря" },
        new() { Employee = e["E-011"], StartsAt = weekStart.AddDays(5), EndsAt = weekStart.AddDays(6), Reason = "Сімейні обставини" },
        new() { Employee = e["E-009"], StartsAt = weekStart.AddDays(4).AddHours(12), EndsAt = weekStart.AddDays(5), Reason = "Навчання" },
        new() { Employee = e["E-002"], StartsAt = weekStart.AddDays(8), EndsAt = weekStart.AddDays(9), Reason = "Відпустка" },
        new() { Employee = e["E-007"], StartsAt = weekStart.AddDays(7), EndsAt = weekStart.AddDays(10), Reason = "Курси підвищення кваліфікації" },
        new() { Employee = e["E-003"], StartsAt = weekStart.AddDays(11), EndsAt = weekStart.AddDays(12), Reason = "Особисті справи" }
    ];

    private static List<Shift> Shifts(Dictionary<string, Employee> e, List<Unavailability> unavailabilities, DateTime weekStart)
    {
        var plan = new (int ZoneId, int TypeId, int StartHour, int Required, string[] Team)[]
        {
            (1, 1, 6, 2, ["E-001", "E-002", "E-003"]),
            (1, 2, 14, 2, ["E-004", "E-005", "E-006"]),
            (2, 1, 6, 1, ["E-007", "E-008"]),
            (2, 2, 14, 1, ["E-009", "E-010"]),
            (3, 3, 22, 1, ["E-011", "E-012"])
        };

        var load = e.Keys.ToDictionary(k => k, _ => 0);
        var shifts = new List<Shift>();

        for (var day = 0; day < 7; day++)
        {
            foreach (var (zoneId, typeId, startHour, required, team) in plan)
            {
                var startsAt = weekStart.AddDays(day).AddHours(startHour);
                var shift = new Shift
                {
                    WorkZoneId = zoneId,
                    ShiftTypeId = typeId,
                    StartsAt = startsAt,
                    EndsAt = startsAt.AddHours(8),
                    RequiredEmployees = required,
                    Status = ShiftStatus.Published,
                    UpdatedAt = DateTime.UtcNow
                };

                var chosen = team
                    .Where(n => load[n] < MaxShiftsPerWeek)
                    .Where(n => !unavailabilities.Any(u => u.Employee == e[n] && u.StartsAt < shift.EndsAt && u.EndsAt > shift.StartsAt))
                    .OrderBy(n => load[n])
                    .ThenBy(n => n)
                    .Take(required);

                foreach (var number in chosen)
                {
                    load[number]++;
                    shift.Assignments.Add(new ShiftAssignment { Employee = e[number], AssignedAt = weekStart.AddDays(-3) });
                }

                shifts.Add(shift);
            }
        }

        var nextWeek = weekStart.AddDays(7);
        shifts.Add(new Shift { WorkZoneId = 1, ShiftTypeId = 1, StartsAt = nextWeek.AddHours(6), EndsAt = nextWeek.AddHours(14), RequiredEmployees = 2, Status = ShiftStatus.Draft, UpdatedAt = DateTime.UtcNow });
        shifts.Add(new Shift { WorkZoneId = 3, ShiftTypeId = 3, StartsAt = nextWeek.AddHours(22), EndsAt = nextWeek.AddHours(30), RequiredEmployees = 1, Status = ShiftStatus.Draft, UpdatedAt = DateTime.UtcNow });

        return shifts;
    }

    private static List<SwapRequest> SwapRequests(Dictionary<string, Employee> e, List<Shift> shifts, DateTime weekStart)
    {
        Shift Find(int day, int zoneId, int typeId) =>
            shifts.Single(s => s.StartsAt.Date == weekStart.AddDays(day) && s.WorkZoneId == zoneId && s.ShiftTypeId == typeId);

        Employee FirstAssigned(Shift s) => s.Assignments.OrderBy(a => a.Employee!.PersonnelNumber).First().Employee!;

        Employee FreeTeammate(Shift s, string[] team) => team
            .Select(n => e[n])
            .First(emp => s.Assignments.All(a => a.Employee != emp));

        var cashMorningWed = Find(2, 1, 1);
        var cashMorningThu = Find(3, 1, 1);
        var cashDayThu = Find(3, 1, 2);
        var hallMorningTue = Find(1, 2, 1);
        var hallMorningWed = Find(2, 2, 1);
        var hallDayMon = Find(0, 2, 2);
        var stockNightFri = Find(4, 3, 3);

        return
        [
            new()
            {
                Type = SwapRequestType.Transfer,
                Shift = cashMorningWed,
                FromEmployee = FirstAssigned(cashMorningWed),
                ToEmployee = FreeTeammate(cashMorningWed, ["E-001", "E-002", "E-003"]),
                Comment = "Прошу передати зміну через навчання",
                CreatedAt = weekStart.AddDays(-2).AddHours(10)
            },
            new()
            {
                Type = SwapRequestType.Transfer,
                Shift = cashMorningThu,
                FromEmployee = FirstAssigned(cashMorningThu),
                ToEmployee = FirstAssigned(cashDayThu),
                Comment = "Сімейні обставини",
                CreatedAt = weekStart.AddDays(-2).AddHours(12)
            },
            new()
            {
                Type = SwapRequestType.Swap,
                Shift = hallMorningTue,
                FromEmployee = FirstAssigned(hallMorningTue),
                ToEmployee = FirstAssigned(hallMorningWed),
                CounterShift = hallMorningWed,
                Comment = "Обмін ранковими змінами",
                CreatedAt = weekStart.AddDays(-1).AddHours(9)
            },
            new()
            {
                Type = SwapRequestType.Transfer,
                Shift = hallDayMon,
                FromEmployee = FirstAssigned(hallDayMon),
                ToEmployee = FreeTeammate(hallDayMon, ["E-009", "E-010"]),
                Status = SwapRequestStatus.Rejected,
                Comment = "Відхилено: немає заміни",
                CreatedAt = weekStart.AddDays(-4).AddHours(15),
                DecidedAt = weekStart.AddDays(-3).AddHours(9)
            },
            new()
            {
                Type = SwapRequestType.Transfer,
                Shift = stockNightFri,
                FromEmployee = FirstAssigned(stockNightFri),
                ToEmployee = FreeTeammate(stockNightFri, ["E-011", "E-012"]),
                Status = SwapRequestStatus.Pending,
                Comment = "Прошу підмінити нічну зміну",
                CreatedAt = weekStart.AddDays(-1).AddHours(18)
            }
        ];
    }
}

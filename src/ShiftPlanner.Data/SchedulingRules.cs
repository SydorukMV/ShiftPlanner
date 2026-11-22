namespace ShiftPlanner.Data;

public static class SchedulingRules
{
    public const int MinRestHours = 11;

    public static DateTime WeekStart(DateTime moment) =>
        DateTime.SpecifyKind(moment.Date.AddDays(-(((int)moment.DayOfWeek + 6) % 7)), DateTimeKind.Unspecified);
}

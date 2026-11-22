namespace ShiftPlanner.Api.Authorization;

public static class AppRoles
{
    public const string Admin = "admin";
    public const string Manager = "manager";
    public const string Employee = "employee";
}

public static class Policies
{
    public const string ManageStaff = nameof(ManageStaff);
    public const string ManageSchedule = nameof(ManageSchedule);
    public const string EmployeeAccess = nameof(EmployeeAccess);
    public const string OwnerOrManager = nameof(OwnerOrManager);
}

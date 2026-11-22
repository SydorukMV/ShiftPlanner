namespace ShiftPlanner.Data.Entities;

public sealed class StaffingRequirement
{
    public int Id { get; set; }
    public int WorkZoneId { get; set; }
    public WorkZone? WorkZone { get; set; }
    public int RoleId { get; set; }
    public Role? Role { get; set; }
    public int MinEmployees { get; set; }
}

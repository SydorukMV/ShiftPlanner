namespace ShiftPlanner.Data.Entities;

public sealed class EmployeeQualification
{
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int QualificationId { get; set; }
    public Qualification? Qualification { get; set; }
    public DateOnly ObtainedOn { get; set; }
}

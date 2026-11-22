using ShiftPlanner.Desktop.Mapping;
using ShiftPlanner.Desktop.Services;

namespace ShiftPlanner.Desktop.Tests;

public class EmployeeMapperTests
{
    [Fact]
    public void ToEditModel_And_ToRequest_RenameWeeklyHoursAndSkipServiceFields()
    {
        var mapper = new EmployeeMapper();
        var dto = new EmployeeDto(7, "E-007", "Софія Олійник", "sofiia@shift.local", 2, "Продавець-консультант", 165m, 36, true);

        var model = mapper.ToEditModel(dto);
        Assert.Equal(36, model.WeeklyHoursLimit);
        Assert.Equal("E-007", model.PersonnelNumber);

        model.WeeklyHoursLimit = 30;
        var request = mapper.ToRequest(model);
        Assert.Equal(new SaveEmployeeRequest("E-007", "Софія Олійник", "sofiia@shift.local", 2, 165m, 30, true), request);
    }
}

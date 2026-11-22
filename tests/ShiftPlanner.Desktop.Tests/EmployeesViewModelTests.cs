using ShiftPlanner.Desktop.Mapping;
using ShiftPlanner.Desktop.Models;
using ShiftPlanner.Desktop.Services;
using ShiftPlanner.Desktop.ViewModels;

namespace ShiftPlanner.Desktop.Tests;

public class EmployeesViewModelTests
{
    private static EmployeeDto Employee(int id, string number, string name, decimal rate, bool active = true) =>
        new(id, number, name, $"{number.ToLowerInvariant()}@shift.local", 1, "Касир", rate, 40, active);

    private static (EmployeesViewModel ViewModel, FakeEmployeeService Service, FakeDialogService Dialogs) Create()
    {
        var service = new FakeEmployeeService();
        service.Employees.AddRange(
        [
            Employee(1, "E-001", "Олена Коваль", 180m),
            Employee(2, "E-002", "Ігор Мельник", 175m),
            Employee(3, "E-003", "Наталія Бондар", 190m, active: false)
        ]);
        var dialogs = new FakeDialogService();
        return (new EmployeesViewModel(service, dialogs, new EmployeeMapper()), service, dialogs);
    }

    [Fact]
    public async Task Load_ServiceReturnsData_FillsCollectionAndResetsBusy()
    {
        var (viewModel, _, _) = Create();

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(3, viewModel.Employees.Count);
        Assert.Equal("Ігор Мельник", viewModel.Employees[0].FullName);
        Assert.False(viewModel.IsBusy);
        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsEmpty);
    }

    [Fact]
    public async Task Load_ServiceFails_SetsErrorResetsBusyAndKeepsPreviousData()
    {
        var (viewModel, service, _) = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        service.Error = new InvalidOperationException("немає з'єднання з БД");

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsBusy);
        Assert.Contains("немає з'єднання з БД", viewModel.ErrorMessage);
        Assert.Equal(3, viewModel.Employees.Count);
    }

    [Fact]
    public void Editor_InvalidForm_SaveDisabled_ThenEnabledAfterFix()
    {
        var roles = new[] { new RoleDto(1, "Касир") };
        var editor = new EmployeeEditorViewModel(new EmployeeEditModel(), roles, isNew: true);

        Assert.True(editor.Model.HasErrors);
        Assert.False(editor.SaveCommand.CanExecute(null));
        Assert.NotEmpty(editor.Model.GetErrors(nameof(EmployeeEditModel.PersonnelNumber)));

        editor.Model.PersonnelNumber = "E-050";
        editor.Model.FullName = "Ірина Гордієнко";
        editor.Model.Email = "not-an-email";
        editor.SelectedRole = roles[0];
        editor.Model.HourlyRate = 168m;
        Assert.False(editor.SaveCommand.CanExecute(null));

        editor.Model.Email = "iryna@shift.local";
        Assert.False(editor.Model.HasErrors);
        Assert.True(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task EditAndDeleteCommands_DependOnSelection()
    {
        var (viewModel, _, _) = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(viewModel.DeleteCommand.CanExecute(null));
        viewModel.SelectedEmployee = viewModel.Employees[0];
        Assert.True(viewModel.DeleteCommand.CanExecute(null));
        Assert.True(viewModel.EditCommand.CanExecute(null));
    }

    [Fact]
    public async Task SearchAndSort_FilterCollectionAndResetHiddenSelection()
    {
        var (viewModel, _, _) = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.SelectedEmployee = viewModel.Employees.Single(e => e.PersonnelNumber == "E-002");

        viewModel.SortOption = EmployeesViewModel.SortByRate;
        Assert.Equal(["E-003", "E-001", "E-002"], viewModel.Employees.Select(e => e.PersonnelNumber));
        Assert.Equal("E-002", viewModel.SelectedEmployee?.PersonnelNumber);

        viewModel.SearchText = "Коваль";
        Assert.Single(viewModel.Employees);
        Assert.Null(viewModel.SelectedEmployee);

        viewModel.SearchText = "немає такого";
        Assert.True(viewModel.IsEmpty);
    }

    [Fact]
    public async Task Delete_UserCancels_ServiceIsNotCalled()
    {
        var (viewModel, service, dialogs) = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.SelectedEmployee = viewModel.Employees[0];
        dialogs.ConfirmResult = false;

        await viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(1, dialogs.ConfirmCalls);
        Assert.Empty(service.Deleted);
        Assert.Equal(3, viewModel.Employees.Count);
    }

    [Fact]
    public async Task Edit_SavesMappedRequestAndUpdatesItem()
    {
        var (viewModel, service, dialogs) = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        var item = viewModel.Employees.Single(e => e.Id == 1);
        viewModel.SelectedEmployee = item;
        dialogs.Editor = editor =>
        {
            editor.Model.WeeklyHoursLimit = 32;
            editor.Model.FullName = "Олена Коваль-Шевчук";
            return true;
        };

        await viewModel.EditCommand.ExecuteAsync(null);

        var request = Assert.Single(service.Saved);
        Assert.Equal(32, request.MaxWeeklyHours);
        Assert.Equal("E-001", request.PersonnelNumber);
        Assert.Equal("Олена Коваль-Шевчук", item.FullName);
        Assert.Equal(32, item.MaxWeeklyHours);
    }
}

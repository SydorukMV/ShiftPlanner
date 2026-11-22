using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShiftPlanner.Desktop.Mapping;
using ShiftPlanner.Desktop.Models;
using ShiftPlanner.Desktop.Services;

namespace ShiftPlanner.Desktop.ViewModels;

public partial class EmployeesViewModel : ViewModelBase
{
    public const string SortByName = "ПІБ (А–Я)";
    public const string SortByNameDesc = "ПІБ (Я–А)";
    public const string SortByRate = "Ставка (спадання)";
    public const string SortByNumber = "Табельний номер";

    private readonly IEmployeeService _service;
    private readonly IDialogService _dialogs;
    private readonly EmployeeMapper _mapper;
    private readonly List<EmployeeItemViewModel> _all = [];
    private IReadOnlyList<RoleDto> _roles = [];

    public EmployeesViewModel(IEmployeeService service, IDialogService dialogs, EmployeeMapper mapper)
    {
        _service = service;
        _dialogs = dialogs;
        _mapper = mapper;
        Employees.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
    }

    public ObservableCollection<EmployeeItemViewModel> Employees { get; } = [];

    public ObservableCollection<UnavailabilityDto> Unavailabilities { get; } = [];

    public IReadOnlyList<string> SortOptions { get; } = [SortByName, SortByNameDesc, SortByRate, SortByNumber];

    public bool IsLoaded { get; private set; }

    public bool IsEmpty => Employees.Count == 0 && !IsBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand))]
    public partial EmployeeItemViewModel? SelectedEmployee { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteUnavailabilityCommand))]
    public partial UnavailabilityDto? SelectedUnavailability { get; set; }

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SortOption { get; set; } = SortByName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand), nameof(EditCommand), nameof(DeleteCommand), nameof(DeleteUnavailabilityCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSortOptionChanged(string value) => ApplyFilter();

    partial void OnSelectedEmployeeChanged(EmployeeItemViewModel? value) => _ = LoadUnavailabilitiesAsync(value);

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var employees = await _service.GetEmployeesAsync();
            _roles = await _service.GetRolesAsync();

            var selectedId = SelectedEmployee?.Id;
            _all.Clear();
            _all.AddRange(employees.Select(e => new EmployeeItemViewModel(e)));
            ApplyFilter(selectedId);
            IsLoaded = true;
            StatusMessage = $"Завантажено працівників: {_all.Count}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося завантажити працівників: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanModify))]
    private async Task AddAsync()
    {
        var editor = new EmployeeEditorViewModel(new EmployeeEditModel(), _roles, isNew: true);
        if (!await _dialogs.EditEmployeeAsync(editor))
        {
            return;
        }

        await RunAsync(async () =>
        {
            var created = await _service.CreateAsync(_mapper.ToRequest(editor.Model));
            var item = new EmployeeItemViewModel(created);
            _all.Add(item);
            ApplyFilter(item.Id);
            StatusMessage = $"Додано працівника {created.FullName}.";
        }, "Не вдалося додати працівника");
    }

    [RelayCommand(CanExecute = nameof(CanModifySelected))]
    private async Task EditAsync()
    {
        if (SelectedEmployee is not { } item)
        {
            return;
        }

        var editor = new EmployeeEditorViewModel(_mapper.ToEditModel(item.Dto), _roles, isNew: false);
        if (!await _dialogs.EditEmployeeAsync(editor))
        {
            return;
        }

        await RunAsync(async () =>
        {
            var updated = await _service.UpdateAsync(item.Id, _mapper.ToRequest(editor.Model));
            item.Update(updated);
            ApplyFilter(item.Id);
            StatusMessage = $"Збережено зміни для {updated.FullName}.";
        }, "Не вдалося зберегти зміни");
    }

    [RelayCommand(CanExecute = nameof(CanModifySelected))]
    private async Task DeleteAsync()
    {
        if (SelectedEmployee is not { } item)
        {
            return;
        }

        if (!await _dialogs.ConfirmAsync("Видалення працівника", $"Видалити працівника {item.FullName} ({item.PersonnelNumber})?"))
        {
            return;
        }

        await RunAsync(async () =>
        {
            await _service.DeleteAsync(item.Id);
            _all.Remove(item);
            ApplyFilter();
            StatusMessage = $"Працівника {item.FullName} видалено.";
        }, "Не вдалося видалити працівника");
    }

    [RelayCommand(CanExecute = nameof(CanDeleteUnavailability))]
    private async Task DeleteUnavailabilityAsync()
    {
        if (SelectedUnavailability is not { } period)
        {
            return;
        }

        if (!await _dialogs.ConfirmAsync("Видалення періоду", $"Видалити період «{period.Reason}»?"))
        {
            return;
        }

        await RunAsync(async () =>
        {
            await _service.DeleteUnavailabilityAsync(period.Id);
            Unavailabilities.Remove(period);
        }, "Не вдалося видалити період");
    }

    [RelayCommand]
    private void ClearError() => ErrorMessage = null;

    private bool CanModify() => !IsBusy;

    private bool CanModifySelected() => SelectedEmployee is not null && !IsBusy;

    private bool CanDeleteUnavailability() => SelectedUnavailability is not null && !IsBusy;

    private void ApplyFilter(int? keepSelectedId = null)
    {
        var selectedId = keepSelectedId ?? SelectedEmployee?.Id;
        var term = SearchText.Trim();
        IEnumerable<EmployeeItemViewModel> query = _all;
        if (term.Length > 0)
        {
            query = query.Where(e => e.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || e.PersonnelNumber.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        query = SortOption switch
        {
            SortByNameDesc => query.OrderByDescending(e => e.FullName),
            SortByRate => query.OrderByDescending(e => e.HourlyRate).ThenBy(e => e.FullName),
            SortByNumber => query.OrderBy(e => e.PersonnelNumber),
            _ => query.OrderBy(e => e.FullName)
        };

        Employees.Clear();
        foreach (var employee in query)
        {
            Employees.Add(employee);
        }

        SelectedEmployee = Employees.FirstOrDefault(e => e.Id == selectedId);
    }

    private async Task LoadUnavailabilitiesAsync(EmployeeItemViewModel? employee)
    {
        Unavailabilities.Clear();
        if (employee is null)
        {
            return;
        }

        try
        {
            var periods = await _service.GetUnavailabilitiesAsync(employee.Id);
            if (SelectedEmployee?.Id != employee.Id)
            {
                return;
            }

            Unavailabilities.Clear();
            foreach (var period in periods)
            {
                Unavailabilities.Add(period);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося завантажити періоди недоступності: {ex.Message}";
        }
    }

    private async Task RunAsync(Func<Task> action, string errorPrefix)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"{errorPrefix}: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}

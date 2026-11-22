using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShiftPlanner.Data;
using ShiftPlanner.Desktop.Services;

namespace ShiftPlanner.Desktop.ViewModels;

public partial class ShiftsViewModel : ViewModelBase
{
    private static readonly WorkZoneDto AllZones = new(0, "Усі зони");

    private readonly IShiftService _service;
    private readonly IDialogService _dialogs;

    public ShiftsViewModel(IShiftService service, IDialogService dialogs, TimeProvider clock)
    {
        _service = service;
        _dialogs = dialogs;
        WeekStart = SchedulingRules.WeekStart(clock.GetLocalNow().DateTime);
        SelectedZone = AllZones;
    }

    public ObservableCollection<WorkZoneDto> Zones { get; } = [AllZones];

    public ObservableCollection<ShiftDto> Shifts { get; } = [];

    public ObservableCollection<AssignmentDto> Assignments { get; } = [];

    public bool IsLoaded { get; private set; }

    public string WeekTitle => $"{WeekStart:dd.MM.yyyy} – {WeekStart.AddDays(6):dd.MM.yyyy}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WeekTitle))]
    public partial DateTime WeekStart { get; set; }

    [ObservableProperty]
    public partial WorkZoneDto? SelectedZone { get; set; }

    [ObservableProperty]
    public partial ShiftDto? SelectedShift { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveAssignmentCommand))]
    public partial AssignmentDto? SelectedAssignment { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveAssignmentCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    partial void OnSelectedShiftChanged(ShiftDto? value) => _ = LoadAssignmentsAsync(value);

    partial void OnSelectedZoneChanged(WorkZoneDto? value)
    {
        if (IsLoaded)
        {
            LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            if (Zones.Count == 1)
            {
                foreach (var zone in await _service.GetWorkZonesAsync())
                {
                    Zones.Add(zone);
                }
            }

            var selectedId = SelectedShift?.Id;
            var zoneId = SelectedZone is { Id: > 0 } zoneFilter ? zoneFilter.Id : (int?)null;
            var shifts = await _service.GetShiftsAsync(WeekStart, zoneId);
            Shifts.Clear();
            foreach (var shift in shifts)
            {
                Shifts.Add(shift);
            }
            SelectedShift = Shifts.FirstOrDefault(s => s.Id == selectedId);
            IsLoaded = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося завантажити зміни: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task PreviousWeekAsync()
    {
        WeekStart = WeekStart.AddDays(-7);
        return LoadAsync();
    }

    [RelayCommand]
    private Task NextWeekAsync()
    {
        WeekStart = WeekStart.AddDays(7);
        return LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanRemoveAssignment))]
    private async Task RemoveAssignmentAsync()
    {
        if (SelectedShift is not { } shift || SelectedAssignment is not { } assignment)
        {
            return;
        }

        if (!await _dialogs.ConfirmAsync("Зняття зі зміни", $"Зняти {assignment.FullName} зі зміни {shift.StartsAt:dd.MM HH:mm} ({shift.WorkZoneName})?"))
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _service.RemoveAssignmentAsync(shift.Id, assignment.EmployeeId);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося зняти працівника: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ClearError() => ErrorMessage = null;

    private bool CanRemoveAssignment() => SelectedAssignment is not null && !IsBusy;

    private async Task LoadAssignmentsAsync(ShiftDto? shift)
    {
        Assignments.Clear();
        if (shift is null)
        {
            return;
        }

        try
        {
            var assignments = await _service.GetAssignmentsAsync(shift.Id);
            if (SelectedShift?.Id != shift.Id)
            {
                return;
            }

            Assignments.Clear();
            foreach (var assignment in assignments)
            {
                Assignments.Add(assignment);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося завантажити призначення: {ex.Message}";
        }
    }
}

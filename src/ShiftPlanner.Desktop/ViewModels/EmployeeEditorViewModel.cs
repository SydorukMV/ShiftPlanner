using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShiftPlanner.Desktop.Models;
using ShiftPlanner.Desktop.Services;

namespace ShiftPlanner.Desktop.ViewModels;

public partial class EmployeeEditorViewModel : ViewModelBase
{
    public EmployeeEditorViewModel(EmployeeEditModel model, IReadOnlyList<RoleDto> roles, bool isNew)
    {
        Model = model;
        Roles = roles;
        IsNew = isNew;
        SelectedRole = roles.FirstOrDefault(r => r.Id == model.RoleId);
        Model.ErrorsChanged += (_, _) =>
        {
            SaveCommand.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(RoleError));
        };
        Model.ValidateAll();
    }

    public event Action<bool>? CloseRequested;

    public EmployeeEditModel Model { get; }

    public IReadOnlyList<RoleDto> Roles { get; }

    public bool IsNew { get; }

    public string? RoleError => Model.GetErrors(nameof(EmployeeEditModel.RoleId)).FirstOrDefault()?.ErrorMessage;

    public string Title => IsNew ? "Новий працівник" : $"Редагування: {Model.FullName}";

    [ObservableProperty]
    public partial RoleDto? SelectedRole { get; set; }

    partial void OnSelectedRoleChanged(RoleDto? value) => Model.RoleId = value?.Id ?? 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        Model.ValidateAll();
        if (!Model.HasErrors)
        {
            CloseRequested?.Invoke(true);
        }
    }

    private bool CanSave() => !Model.HasErrors;

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(false);
}

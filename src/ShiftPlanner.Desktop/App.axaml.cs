using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Seeding;
using ShiftPlanner.Desktop.Mapping;
using ShiftPlanner.Desktop.Services;
using ShiftPlanner.Desktop.ViewModels;
using ShiftPlanner.Desktop.Views;

namespace ShiftPlanner.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var provider = ConfigureServices();
            var window = provider.GetRequiredService<MainWindow>();
            var viewModel = provider.GetRequiredService<MainWindowViewModel>();
            window.DataContext = viewModel;
            desktop.MainWindow = window;
            viewModel.ShowEmployeesCommand.Execute(null);
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static ServiceProvider ConfigureServices()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        var services = new ServiceCollection();
        services.AddDbContextFactory<ShiftPlannerDbContext>(options => options
            .UseSqlServer(configuration.GetConnectionString("ShiftPlannerDb"))
            .UseShiftPlannerSeeding());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<EmployeeMapper>();
        services.AddSingleton<IEmployeeService, EmployeeService>();
        services.AddSingleton<IShiftService, ShiftService>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<IDialogService>(sp => new DialogService(() => sp.GetRequiredService<MainWindow>()));
        services.AddTransient<EmployeesViewModel>();
        services.AddTransient<ShiftsViewModel>();
        services.AddTransient<MainWindowViewModel>();

        var provider = services.BuildServiceProvider();
        using var db = provider.GetRequiredService<IDbContextFactory<ShiftPlannerDbContext>>().CreateDbContext();
        db.Database.Migrate();
        return provider;
    }
}

using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Seeding;
using ShiftPlanner.Lab2;
using ShiftPlanner.Lab2.Ado;
using ShiftPlanner.Lab2.Ef;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("uk-UA");
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);

var connectionString = builder.Configuration.GetConnectionString("ShiftPlannerDb")
    ?? throw new InvalidOperationException("Connection string ShiftPlannerDb is missing.");

builder.Services.AddDbContextFactory<ShiftPlannerDbContext>(options => options
    .UseSqlServer(connectionString)
    .UseShiftPlannerSeeding());

builder.Services.AddSingleton(new AdoEmployeeRepository(connectionString));
builder.Services.AddSingleton(new AdoUnavailabilityRepository(connectionString));
builder.Services.AddSingleton(new AdoScheduleQueries(connectionString));
builder.Services.AddSingleton(sp => new AdoSwapApprovalService(connectionString, sp.GetRequiredService<ILogger<AdoSwapApprovalService>>()));
builder.Services.AddSingleton(new SqlDiagnostics(connectionString));
builder.Services.AddTransient<EfWorkZoneService>();
builder.Services.AddTransient<EfShiftService>();
builder.Services.AddTransient<EfSwapRequestService>();
builder.Services.AddTransient<ScheduleTemplateService>();
builder.Services.AddTransient<ScheduleQueries>();
builder.Services.AddTransient<ConcurrencyDemo>();
builder.Services.AddTransient<DemoRunner>();

using var host = builder.Build();

var factory = host.Services.GetRequiredService<IDbContextFactory<ShiftPlannerDbContext>>();
await using (var db = await factory.CreateDbContextAsync())
{
    if (args.Contains("--reset"))
    {
        await db.Database.EnsureDeletedAsync();
    }
    await db.Database.MigrateAsync();
}

using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
await host.Services.GetRequiredService<DemoRunner>().RunAsync(cts.Token);

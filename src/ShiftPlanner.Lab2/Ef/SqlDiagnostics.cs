using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using ShiftPlanner.Data;

namespace ShiftPlanner.Lab2.Ef;

public sealed class SqlDiagnostics(string connectionString)
{
    public int ExecutedCommands { get; private set; }
    public List<string> Log { get; } = [];

    public ShiftPlannerDbContext CreateLoggedContext()
    {
        var options = new DbContextOptionsBuilder<ShiftPlannerDbContext>()
            .UseSqlServer(connectionString)
            .LogTo(message =>
            {
                ExecutedCommands++;
                Log.Add(message);
            }, [RelationalEventId.CommandExecuted], LogLevel.Information)
            .EnableDetailedErrors()
            .Options;
        return new ShiftPlannerDbContext(options);
    }

    public void Reset()
    {
        ExecutedCommands = 0;
        Log.Clear();
    }
}

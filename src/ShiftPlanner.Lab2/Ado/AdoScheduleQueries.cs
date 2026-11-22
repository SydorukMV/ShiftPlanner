using System.Data;
using Microsoft.Data.SqlClient;

namespace ShiftPlanner.Lab2.Ado;

public sealed class AdoScheduleQueries(string connectionString)
{
    public async Task<IReadOnlyList<ScheduleRow>> GetScheduleAsync(DateTime from, DateTime to, int? zoneId, CancellationToken ct)
    {
        const string sql = """
            SELECT s.Id, s.StartsAt, s.EndsAt, z.Name, t.Name, e.PersonnelNumber, e.FullName, r.Name
            FROM ShiftAssignments AS sa
            INNER JOIN Shifts AS s ON s.Id = sa.ShiftId
            INNER JOIN WorkZones AS z ON z.Id = s.WorkZoneId
            INNER JOIN ShiftTypes AS t ON t.Id = s.ShiftTypeId
            INNER JOIN Employees AS e ON e.Id = sa.EmployeeId
            INNER JOIN Roles AS r ON r.Id = e.RoleId
            WHERE s.StartsAt >= @from AND s.StartsAt < @to
              AND (@zoneId IS NULL OR s.WorkZoneId = @zoneId)
              AND s.Status <> N'Cancelled'
            ORDER BY s.StartsAt, z.Name, e.FullName;
            """;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@from", SqlDbType.DateTime2).Value = from;
        command.Parameters.Add("@to", SqlDbType.DateTime2).Value = to;
        command.Parameters.Add("@zoneId", SqlDbType.Int).Value = (object?)zoneId ?? DBNull.Value;

        await connection.OpenAsync(ct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<ScheduleRow>();
        while (await reader.ReadAsync(ct))
        {
            result.Add(new ScheduleRow(
                reader.GetInt32(0), reader.GetDateTime(1), reader.GetDateTime(2), reader.GetString(3),
                reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7)));
        }
        return result;
    }

    public async Task<IReadOnlyList<WorkloadRow>> GetWeeklyWorkloadAsync(DateTime weekStart, CancellationToken ct)
    {
        const string sql = """
            SELECT e.Id, e.PersonnelNumber, e.FullName, e.MaxWeeklyHours,
                   COUNT(s.Id) AS ShiftCount,
                   SUM(DATEDIFF(MINUTE, s.StartsAt, s.EndsAt)) / 60.0 AS TotalHours,
                   MIN(s.StartsAt) AS FirstShiftStart,
                   MAX(s.EndsAt) AS LastShiftEnd
            FROM Employees AS e
            LEFT JOIN ShiftAssignments AS sa ON sa.EmployeeId = e.Id
            LEFT JOIN Shifts AS s ON s.Id = sa.ShiftId AND s.StartsAt >= @from AND s.StartsAt < @to
            WHERE e.IsActive = 1
            GROUP BY e.Id, e.PersonnelNumber, e.FullName, e.MaxWeeklyHours
            ORDER BY TotalHours DESC, e.FullName;
            """;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@from", SqlDbType.DateTime2).Value = weekStart;
        command.Parameters.Add("@to", SqlDbType.DateTime2).Value = weekStart.AddDays(7);

        await connection.OpenAsync(ct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<WorkloadRow>();
        while (await reader.ReadAsync(ct))
        {
            result.Add(new WorkloadRow(
                reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3),
                reader.GetInt32(4),
                reader.IsDBNull(5) ? 0m : reader.GetDecimal(5),
                reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                reader.IsDBNull(7) ? null : reader.GetDateTime(7)));
        }
        return result;
    }
}

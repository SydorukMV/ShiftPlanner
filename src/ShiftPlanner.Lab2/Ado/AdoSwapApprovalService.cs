using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using ShiftPlanner.Data;

namespace ShiftPlanner.Lab2.Ado;

public sealed class AdoSwapApprovalService(string connectionString, ILogger<AdoSwapApprovalService> logger)
{
    private sealed record PendingRequest(string Type, int ShiftId, int FromEmployeeId, int ToEmployeeId, int? CounterShiftId);

    public async Task ApproveAsync(int requestId, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        try
        {
            var request = await ReadPendingRequestAsync(connection, transaction, requestId, ct)
                ?? throw new BusinessRuleException($"Запит #{requestId} не знайдено або він уже розглянутий.");

            await MarkApprovedAsync(connection, transaction, requestId, ct);
            await ReassignAsync(connection, transaction, request.ShiftId, request.FromEmployeeId, request.ToEmployeeId, ct);
            if (request.CounterShiftId is int counterShiftId)
            {
                await ReassignAsync(connection, transaction, counterShiftId, request.ToEmployeeId, request.FromEmployeeId, ct);
            }

            await TouchShiftsAsync(connection, transaction, request.ShiftId, request.CounterShiftId, ct);

            await EnsureScheduleIsValidAsync(connection, transaction, request.ToEmployeeId, request.ShiftId, ct);
            if (request.CounterShiftId is int counterId)
            {
                await EnsureScheduleIsValidAsync(connection, transaction, request.FromEmployeeId, counterId, ct);
            }

            await transaction.CommitAsync(ct);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackError)
            {
                logger.LogWarning(rollbackError, "Rollback failed.");
            }
            throw;
        }
    }

    private static async Task<PendingRequest?> ReadPendingRequestAsync(SqlConnection connection, SqlTransaction transaction, int requestId, CancellationToken ct)
    {
        const string sql = """
            SELECT Type, ShiftId, FromEmployeeId, ToEmployeeId, CounterShiftId
            FROM SwapRequests WITH (UPDLOCK)
            WHERE Id = @id AND Status = N'Pending';
            """;

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@id", SqlDbType.Int).Value = requestId;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return new PendingRequest(
            reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3),
            reader.IsDBNull(4) ? null : reader.GetInt32(4));
    }

    private static async Task MarkApprovedAsync(SqlConnection connection, SqlTransaction transaction, int requestId, CancellationToken ct)
    {
        const string sql = "UPDATE SwapRequests SET Status = N'Approved', DecidedAt = SYSUTCDATETIME() WHERE Id = @id;";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@id", SqlDbType.Int).Value = requestId;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task ReassignAsync(SqlConnection connection, SqlTransaction transaction, int shiftId, int fromEmployeeId, int toEmployeeId, CancellationToken ct)
    {
        const string sql = """
            UPDATE ShiftAssignments
            SET EmployeeId = @toEmployeeId, AssignedAt = SYSUTCDATETIME()
            WHERE ShiftId = @shiftId AND EmployeeId = @fromEmployeeId;
            """;

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@shiftId", SqlDbType.Int).Value = shiftId;
        command.Parameters.Add("@fromEmployeeId", SqlDbType.Int).Value = fromEmployeeId;
        command.Parameters.Add("@toEmployeeId", SqlDbType.Int).Value = toEmployeeId;

        try
        {
            if (await command.ExecuteNonQueryAsync(ct) == 0)
            {
                throw new BusinessRuleException($"Працівник #{fromEmployeeId} не призначений на зміну #{shiftId}.");
            }
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new BusinessRuleException($"Працівник #{toEmployeeId} вже призначений на зміну #{shiftId}.");
        }
    }

    private static async Task TouchShiftsAsync(SqlConnection connection, SqlTransaction transaction, int shiftId, int? counterShiftId, CancellationToken ct)
    {
        const string sql = "UPDATE Shifts SET UpdatedAt = SYSUTCDATETIME() WHERE Id = @shiftId OR Id = @counterShiftId;";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@shiftId", SqlDbType.Int).Value = shiftId;
        command.Parameters.Add("@counterShiftId", SqlDbType.Int).Value = (object?)counterShiftId ?? DBNull.Value;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task EnsureScheduleIsValidAsync(SqlConnection connection, SqlTransaction transaction, int employeeId, int shiftId, CancellationToken ct)
    {
        const string sql = """
            DECLARE @startsAt datetime2(0), @endsAt datetime2(0);
            SELECT @startsAt = StartsAt, @endsAt = EndsAt FROM Shifts WHERE Id = @shiftId;

            SELECT
                (SELECT COUNT(*)
                 FROM ShiftAssignments AS sa
                 INNER JOIN Shifts AS s ON s.Id = sa.ShiftId
                 WHERE sa.EmployeeId = @employeeId AND s.Id <> @shiftId AND s.Status <> N'Cancelled'
                   AND s.StartsAt < DATEADD(HOUR, @minRest, @endsAt)
                   AND s.EndsAt > DATEADD(HOUR, -@minRest, @startsAt)) AS RestConflicts,
                (SELECT COUNT(*)
                 FROM Unavailabilities AS u
                 WHERE u.EmployeeId = @employeeId AND u.StartsAt < @endsAt AND u.EndsAt > @startsAt) AS Unavailable,
                (SELECT SUM(DATEDIFF(MINUTE, s.StartsAt, s.EndsAt))
                 FROM ShiftAssignments AS sa
                 INNER JOIN Shifts AS s ON s.Id = sa.ShiftId
                 WHERE sa.EmployeeId = @employeeId AND s.Status <> N'Cancelled'
                   AND s.StartsAt >= @weekStart AND s.StartsAt < DATEADD(DAY, 7, @weekStart)) AS WeekMinutes,
                (SELECT MaxWeeklyHours FROM Employees WHERE Id = @employeeId) AS MaxWeeklyHours;
            """;

        var weekStart = await GetWeekStartAsync(connection, transaction, shiftId, ct);

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@employeeId", SqlDbType.Int).Value = employeeId;
        command.Parameters.Add("@shiftId", SqlDbType.Int).Value = shiftId;
        command.Parameters.Add("@minRest", SqlDbType.Int).Value = SchedulingRules.MinRestHours;
        command.Parameters.Add("@weekStart", SqlDbType.DateTime2).Value = weekStart;

        await using var reader = await command.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        var restConflicts = reader.GetInt32(0);
        var unavailable = reader.GetInt32(1);
        var weekHours = reader.IsDBNull(2) ? 0 : reader.GetInt32(2) / 60.0;
        var maxHours = reader.GetInt32(3);

        if (restConflicts > 0)
        {
            throw new BusinessRuleException($"Працівник #{employeeId}: перетин змін або відпочинок менше {SchedulingRules.MinRestHours} год.");
        }
        if (unavailable > 0)
        {
            throw new BusinessRuleException($"Працівник #{employeeId} недоступний у час зміни #{shiftId}.");
        }
        if (weekHours > maxHours)
        {
            throw new BusinessRuleException($"Працівник #{employeeId}: {weekHours:0.#} год за тиждень перевищують ліміт {maxHours} год.");
        }
    }

    private static async Task<DateTime> GetWeekStartAsync(SqlConnection connection, SqlTransaction transaction, int shiftId, CancellationToken ct)
    {
        await using var command = new SqlCommand("SELECT StartsAt FROM Shifts WHERE Id = @shiftId;", connection, transaction);
        command.Parameters.Add("@shiftId", SqlDbType.Int).Value = shiftId;
        var startsAt = (DateTime)(await command.ExecuteScalarAsync(ct))!;
        return SchedulingRules.WeekStart(startsAt);
    }
}

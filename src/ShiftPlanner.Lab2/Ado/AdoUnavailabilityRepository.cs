using System.Data;
using Microsoft.Data.SqlClient;

namespace ShiftPlanner.Lab2.Ado;

public sealed class AdoUnavailabilityRepository(string connectionString)
{
    public async Task<int> CreateAsync(UnavailabilityInput input, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO Unavailabilities(EmployeeId, StartsAt, EndsAt, Reason)
            OUTPUT INSERTED.Id
            VALUES (@employeeId, @startsAt, @endsAt, @reason);
            """;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddInputParameters(command, input);

        await connection.OpenAsync(ct);
        try
        {
            return Convert.ToInt32(await command.ExecuteScalarAsync(ct));
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new DataConflictException("Працівника не існує або кінець періоду не пізніше за початок.", ex);
        }
    }

    public async Task<IReadOnlyList<UnavailabilityRecord>> GetByEmployeeAsync(int employeeId, CancellationToken ct)
    {
        const string sql = """
            SELECT u.Id, u.EmployeeId, e.FullName, u.StartsAt, u.EndsAt, u.Reason
            FROM Unavailabilities AS u
            INNER JOIN Employees AS e ON e.Id = u.EmployeeId
            WHERE u.EmployeeId = @employeeId
            ORDER BY u.StartsAt;
            """;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@employeeId", SqlDbType.Int).Value = employeeId;

        await connection.OpenAsync(ct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<UnavailabilityRecord>();
        while (await reader.ReadAsync(ct))
        {
            result.Add(new UnavailabilityRecord(
                reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                reader.GetDateTime(3), reader.GetDateTime(4), reader.GetString(5)));
        }
        return result;
    }

    public async Task<bool> UpdateAsync(int id, UnavailabilityInput input, CancellationToken ct)
    {
        const string sql = """
            UPDATE Unavailabilities
            SET EmployeeId = @employeeId, StartsAt = @startsAt, EndsAt = @endsAt, Reason = @reason
            WHERE Id = @id;
            """;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        AddInputParameters(command, input);

        await connection.OpenAsync(ct);
        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<DeleteResult> DeleteAsync(int id, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand("DELETE FROM Unavailabilities WHERE Id = @id;", connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;

        await connection.OpenAsync(ct);
        return await command.ExecuteNonQueryAsync(ct) > 0 ? DeleteResult.Deleted : DeleteResult.NotFound;
    }

    private static void AddInputParameters(SqlCommand command, UnavailabilityInput input)
    {
        command.Parameters.Add("@employeeId", SqlDbType.Int).Value = input.EmployeeId;
        command.Parameters.Add("@startsAt", SqlDbType.DateTime2).Value = input.StartsAt;
        command.Parameters.Add("@endsAt", SqlDbType.DateTime2).Value = input.EndsAt;
        command.Parameters.Add("@reason", SqlDbType.NVarChar, 300).Value = input.Reason;
    }
}

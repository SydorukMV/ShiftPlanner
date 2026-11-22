using System.Data;
using Microsoft.Data.SqlClient;

namespace ShiftPlanner.Lab2.Ado;

public sealed class AdoEmployeeRepository(string connectionString)
{
    private const string SelectSql = """
        SELECT e.Id, e.PersonnelNumber, e.FullName, e.Email, e.RoleId, r.Name,
               e.HourlyRate, e.MaxWeeklyHours, e.IsActive
        FROM Employees AS e
        INNER JOIN Roles AS r ON r.Id = e.RoleId
        """;

    public async Task<int> CreateAsync(EmployeeInput input, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO Employees(PersonnelNumber, FullName, Email, RoleId, HourlyRate, MaxWeeklyHours, IsActive)
            OUTPUT INSERTED.Id
            VALUES (@number, @fullName, @email, @roleId, @rate, @maxHours, 1);
            """;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddInputParameters(command, input);

        await connection.OpenAsync(ct);
        try
        {
            return Convert.ToInt32(await command.ExecuteScalarAsync(ct));
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new DataConflictException($"Працівник з табельним номером {input.PersonnelNumber} або email {input.Email} вже існує.", ex);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new DataConflictException("Дані порушують обмеження бази даних (роль, ставка або ліміт годин).", ex);
        }
    }

    public async Task<EmployeeRecord?> GetByIdAsync(int id, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(SelectSql + " WHERE e.Id = @id;", connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;

        await connection.OpenAsync(ct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<EmployeeRecord>> SearchAsync(int? roleId, string? search, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        var sql = new System.Text.StringBuilder(SelectSql).Append(" WHERE 1 = 1");

        if (roleId is not null)
        {
            sql.Append(" AND e.RoleId = @roleId");
            command.Parameters.Add("@roleId", SqlDbType.Int).Value = roleId.Value;
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql.Append(" AND e.FullName LIKE @search");
            command.Parameters.Add("@search", SqlDbType.NVarChar, 152).Value = $"%{search}%";
        }

        sql.Append(" ORDER BY e.FullName;");
        command.CommandText = sql.ToString();

        await connection.OpenAsync(ct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<EmployeeRecord>();
        while (await reader.ReadAsync(ct))
        {
            result.Add(Map(reader));
        }
        return result;
    }

    public async Task<bool> UpdateAsync(int id, EmployeeInput input, CancellationToken ct)
    {
        const string sql = """
            UPDATE Employees
            SET PersonnelNumber = @number, FullName = @fullName, Email = @email,
                RoleId = @roleId, HourlyRate = @rate, MaxWeeklyHours = @maxHours
            WHERE Id = @id;
            """;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        AddInputParameters(command, input);

        await connection.OpenAsync(ct);
        try
        {
            return await command.ExecuteNonQueryAsync(ct) > 0;
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new DataConflictException($"Табельний номер {input.PersonnelNumber} або email {input.Email} вже використовується.", ex);
        }
    }

    public async Task<DeleteResult> DeleteAsync(int id, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand("DELETE FROM Employees WHERE Id = @id;", connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;

        await connection.OpenAsync(ct);
        try
        {
            return await command.ExecuteNonQueryAsync(ct) > 0 ? DeleteResult.Deleted : DeleteResult.NotFound;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return DeleteResult.HasDependencies;
        }
    }

    private static void AddInputParameters(SqlCommand command, EmployeeInput input)
    {
        command.Parameters.Add("@number", SqlDbType.VarChar, 10).Value = input.PersonnelNumber;
        command.Parameters.Add("@fullName", SqlDbType.NVarChar, 150).Value = input.FullName;
        command.Parameters.Add("@email", SqlDbType.NVarChar, 254).Value = input.Email;
        command.Parameters.Add("@roleId", SqlDbType.Int).Value = input.RoleId;
        var rate = command.Parameters.Add("@rate", SqlDbType.Decimal);
        rate.Precision = 10;
        rate.Scale = 2;
        rate.Value = input.HourlyRate;
        command.Parameters.Add("@maxHours", SqlDbType.Int).Value = input.MaxWeeklyHours;
    }

    private static EmployeeRecord Map(SqlDataReader reader) => new(
        reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
        reader.GetInt32(4), reader.GetString(5), reader.GetDecimal(6), reader.GetInt32(7), reader.GetBoolean(8));
}

using Npgsql;

namespace Umbrine.Migrator;

// Local login creation is host infrastructure. Modules retain schema/table grant ownership.
internal static class DatabaseRoles
{
    internal static async Task<bool> ConfigureAsync(
        string setup,
        string role,
        string? password,
        CancellationToken token
    )
    {
        if (password is not { Length: > 0 })
            return false;
        await using var connection = new NpgsqlConnection(setup);
        await connection.OpenAsync(token);
        await using var format = new NpgsqlCommand(
            """
            SELECT format('%s ROLE %I LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L',
                CASE WHEN EXISTS (SELECT 1 FROM pg_roles WHERE rolname = @role) THEN 'ALTER' ELSE 'CREATE' END,
                @role, @password)
            """,
            connection
        );
        format.Parameters.AddWithValue("role", role);
        format.Parameters.AddWithValue("password", password);
        var statement = (string)(await format.ExecuteScalarAsync(token))!;
        await using var create = new NpgsqlCommand(statement, connection);
        await create.ExecuteNonQueryAsync(token);
        return true;
    }
}

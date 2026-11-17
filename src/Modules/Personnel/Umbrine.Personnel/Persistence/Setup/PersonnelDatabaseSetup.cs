using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.Personnel.Persistence.Setup;

public static class PersonnelDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken token
    )
    {
        await using var db = PersonnelDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(token);
        if (!provisionRuntime)
            return;
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(token);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA personnel TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON personnel.people, personnel.role_assignments TO umbrine_customer;
            GRANT SELECT, INSERT ON personnel.history TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(token);
    }
}

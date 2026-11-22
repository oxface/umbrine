using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.Handbook.Persistence.Setup;

public static class HandbookDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken cancellationToken
    )
    {
        await using var db = HandbookDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA handbook TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON handbook.pages TO umbrine_customer;
            GRANT SELECT, INSERT ON handbook.history TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }
}

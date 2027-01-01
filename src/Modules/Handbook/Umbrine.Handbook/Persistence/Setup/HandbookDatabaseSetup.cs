using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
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
        await TenantRls.ApplyAsync(db, cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA handbook TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON handbook.pages TO umbrine_customer;
            GRANT SELECT, INSERT ON handbook.history, handbook.draft_conversations TO umbrine_customer;
            GRANT UPDATE ("State", "Version") ON handbook.draft_conversations TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Verifies the deployed row security policies for the customer runtime login.</summary>
    /// <param name="customerConnection">An open connection of that login without a transaction.</param>
    /// <param name="cancellationToken">Cancels the verification.</param>
    /// <exception cref="InvalidOperationException">A policy or the login differs from the model's requirements.</exception>
    public static async Task<IReadOnlyList<TenantRlsTable>> VerifyRowSecurityAsync(
        NpgsqlConnection customerConnection,
        CancellationToken cancellationToken
    )
    {
        await using var db = HandbookDesignTimeFactory.Create(customerConnection.ConnectionString);
        return await TenantRls.VerifyAsync(db, customerConnection, cancellationToken);
    }

    /// <summary>Exposes only an approved published page through the workforce runtime login.</summary>
    public static async Task ProvisionOperatorAsync(
        string setupConnectionString,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA handbook TO umbrine_operator;
            GRANT EXECUTE ON FUNCTION handbook.read_support_page(uuid, uuid, text, text) TO umbrine_operator;
            """,
            connection
        );
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

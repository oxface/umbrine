using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Umbrine.Access.Persistence.Setup;

/// <summary>Explicit setup-only composition. Runtime hosts do not call this entry point.</summary>
public static class AccessDatabaseSetup
{
    public static async Task ApplyAsync(
        IServiceProvider services,
        string setupConnectionString,
        string? runtimePassword,
        string? workerPassword,
        CancellationToken cancellationToken
    )
    {
        var contexts = services.GetRequiredService<IDbContextFactory<AccessDbContext>>();
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);

        if (runtimePassword is { Length: > 0 })
            await ProvisionRoleAsync(
                setupConnectionString,
                "umbrine_access",
                runtimePassword,
                false,
                cancellationToken
            );
        if (workerPassword is { Length: > 0 })
            await ProvisionRoleAsync(
                setupConnectionString,
                "umbrine_access_worker",
                workerPassword,
                true,
                cancellationToken
            );
    }

    private static async Task ProvisionRoleAsync(
        string setupConnectionString,
        string role,
        string password,
        bool worker,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var format = new NpgsqlCommand(
            """
            SELECT format(
                '%s ROLE %I LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L',
                CASE WHEN EXISTS (SELECT 1 FROM pg_roles WHERE rolname = @role)
                    THEN 'ALTER' ELSE 'CREATE' END,
                @role, @password)
            """,
            connection
        );
        format.Parameters.AddWithValue("role", role);
        format.Parameters.AddWithValue("password", password);
        var statement = (string)(await format.ExecuteScalarAsync(cancellationToken))!;
        await using var createRole = new NpgsqlCommand(statement, connection);
        await createRole.ExecuteNonQueryAsync(cancellationToken);

        await using var grants = new NpgsqlCommand(
            worker
                ? """
                GRANT USAGE ON SCHEMA access TO umbrine_access_worker;
                GRANT SELECT, UPDATE ON access.outbox_messages TO umbrine_access_worker;
                GRANT SELECT ON access.invitations TO umbrine_access_worker;
                """
                : """
                GRANT USAGE ON SCHEMA access TO umbrine_access;
                GRANT SELECT, INSERT, UPDATE ON
                    access.accounts, access.external_identities, access.organizations, access.memberships, access.invitations
                    TO umbrine_access;
                GRANT SELECT, INSERT ON access.organization_addresses, access.history, access.outbox_messages TO umbrine_access;
                """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }
}

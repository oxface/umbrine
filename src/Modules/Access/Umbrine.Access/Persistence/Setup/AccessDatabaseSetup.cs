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
        CancellationToken cancellationToken
    )
    {
        var contexts = services.GetRequiredService<IDbContextFactory<AccessDbContext>>();
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);

        if (runtimePassword is not { Length: > 0 })
            return;

        await ProvisionRuntimeRoleAsync(setupConnectionString, runtimePassword, cancellationToken);
    }

    private static async Task ProvisionRuntimeRoleAsync(
        string setupConnectionString,
        string password,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);

        const string role = "umbrine_access";
        await using var exists = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = @role)",
            connection
        );
        exists.Parameters.AddWithValue("role", role);
        bool found = (bool)(await exists.ExecuteScalarAsync(cancellationToken))!;

        await using var format = new NpgsqlCommand(
            found
                ? "SELECT format('ALTER ROLE %I LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L', @role, @password)"
                : "SELECT format('CREATE ROLE %I LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L', @role, @password)",
            connection
        );
        format.Parameters.AddWithValue("role", role);
        format.Parameters.AddWithValue("password", password);
        var statement = (string)(await format.ExecuteScalarAsync(cancellationToken))!;
        await using var createRole = new NpgsqlCommand(statement, connection);
        await createRole.ExecuteNonQueryAsync(cancellationToken);

        await using var grants = new NpgsqlCommand(
            "GRANT USAGE ON SCHEMA access TO umbrine_access; GRANT SELECT, INSERT, UPDATE ON access.accounts, access.external_identities, access.organizations, access.memberships TO umbrine_access; GRANT SELECT, INSERT ON access.history TO umbrine_access;",
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }
}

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
        bool provisionRuntime,
        bool provisionWorker,
        CancellationToken cancellationToken
    )
    {
        var contexts = services.GetRequiredService<IDbContextFactory<AccessDbContext>>();
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        if (provisionRuntime)
        {
            await using var grants = new NpgsqlCommand(
                """
                GRANT USAGE ON SCHEMA access TO umbrine_customer;
                GRANT SELECT, INSERT, UPDATE ON
                    access.accounts, access.external_identities, access.organizations, access.memberships, access.invitations, access.business_grants, access.business_roles, access.business_role_memberships
                    TO umbrine_customer;
                GRANT SELECT, INSERT ON access.organization_structures, access.organization_structure_definitions TO umbrine_customer;
                GRANT UPDATE ("Version") ON access.organization_structures TO umbrine_customer;
                GRANT UPDATE ("Name", "ParentId", "ArchivedAt") ON access.organization_structure_definitions TO umbrine_customer;
                GRANT SELECT, INSERT ON access.organization_unit_leads TO umbrine_customer;
                GRANT UPDATE ("EndsOn", "CancelledAt") ON access.organization_unit_leads TO umbrine_customer;
                GRANT SELECT, INSERT ON access.organization_addresses, access.history, access.outbox_messages TO umbrine_customer;
                """,
                connection
            );
            await grants.ExecuteNonQueryAsync(cancellationToken);
        }

        if (provisionWorker)
        {
            await using var grants = new NpgsqlCommand(
                """
                GRANT USAGE ON SCHEMA access TO umbrine_access_worker;
                GRANT SELECT, UPDATE ON access.outbox_messages TO umbrine_access_worker;
                GRANT SELECT ON access.invitations TO umbrine_access_worker;
                """,
                connection
            );
            await grants.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    public static async Task ProvisionOperatorAsync(
        string setupConnectionString,
        CancellationToken token
    )
    {
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(token);
        await using var grants = new NpgsqlCommand(
            "GRANT USAGE ON SCHEMA access TO umbrine_operator; GRANT SELECT ON access.organizations TO umbrine_operator;",
            connection
        );
        await grants.ExecuteNonQueryAsync(token);
    }
}

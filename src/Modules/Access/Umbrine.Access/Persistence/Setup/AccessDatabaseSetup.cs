using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Availability;
using Umbrine.Access.Operations;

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
        await using var availability = OrganizationAvailabilityDbContext.Create(
            setupConnectionString
        );
        await availability.Database.MigrateAsync(cancellationToken);
        await using var operations = OrganizationOperationsDbContext.Create(setupConnectionString);
        await operations.Database.MigrateAsync(cancellationToken);

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        if (provisionRuntime)
        {
            await using var grants = new NpgsqlCommand(
                """
                GRANT USAGE ON SCHEMA access TO umbrine_customer;
                GRANT SELECT ON access.organization_availability, access.expert_publishing_policy, access.support_sessions TO umbrine_customer;
                GRANT UPDATE ("ApprovedBy", "EffectiveUserId", "ApproverReadmissionId", "EffectiveReadmissionId", "PageSlug", "PublishedVersion", "ExpiresAt", "RevokedAt", "Version") ON access.support_sessions TO umbrine_customer;
                GRANT SELECT, INSERT ON access.operations_history TO umbrine_customer;
                GRANT SELECT, INSERT, UPDATE ON
                    access.accounts, access.external_identities, access.organizations, access.memberships, access.invitations, access.business_grants, access.business_roles, access.business_role_memberships
                    TO umbrine_customer;
                GRANT SELECT, INSERT ON access.organization_structures, access.organization_structure_definitions TO umbrine_customer;
                GRANT UPDATE ("Version") ON access.organization_structures TO umbrine_customer;
                GRANT UPDATE ("Name", "ParentId", "ArchivedAt") ON access.organization_structure_definitions TO umbrine_customer;
                GRANT SELECT, INSERT ON access.organization_unit_leads TO umbrine_customer;
                GRANT UPDATE ("EndsOn", "CancelledAt") ON access.organization_unit_leads TO umbrine_customer;
                REVOKE UPDATE ON access.organizations FROM umbrine_customer;
                GRANT UPDATE ("Name", "Slug", "TimeZoneId", "WorkingDayNumbers", "Holidays", "LocationHolidays", "Version", "ExpertPublishingEnabled") ON access.organizations TO umbrine_customer;
                GRANT SELECT, INSERT, UPDATE ON access.workflow_notice_receipts, access.workflow_email_preferences TO umbrine_customer;
                GRANT SELECT, INSERT, UPDATE ON access.daily_write_usage TO umbrine_customer;
                GRANT SELECT, INSERT, UPDATE, DELETE ON access.customer_sessions TO umbrine_customer;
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
                GRANT SELECT ON access.organization_availability TO umbrine_access_worker;
                GRANT EXECUTE ON FUNCTION access.invitation_superseded_by_readmission(uuid, uuid) TO umbrine_access_worker;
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
            """
            GRANT USAGE ON SCHEMA access TO umbrine_operator;
            GRANT SELECT ON access.organizations TO umbrine_operator;
            GRANT SELECT, INSERT ON access.organization_availability TO umbrine_operator;
            GRANT UPDATE ("IsActive", "Version") ON access.organization_availability TO umbrine_operator;
            GRANT SELECT, INSERT ON access.organization_availability_history, access.operations_history TO umbrine_operator;
            GRANT SELECT, INSERT ON access.expert_publishing_policy TO umbrine_operator;
            GRANT UPDATE ("Entitled", "RolloutEligible", "Version") ON access.expert_publishing_policy TO umbrine_operator;
            GRANT SELECT ON access.support_sessions TO umbrine_operator;
            GRANT INSERT ("Id", "OrganizationId", "StaffIssuer", "StaffSubject", "OperatorName", "Reason", "RequestedAt", "Version")
                ON access.support_sessions TO umbrine_operator;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(token);
    }
}

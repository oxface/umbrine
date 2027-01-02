using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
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
        await TenantRls.ApplyAsync(db, token);
        if (!provisionRuntime)
            return;
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(token);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA personnel TO umbrine_customer;
            GRANT SELECT, INSERT ON personnel.employment_periods TO umbrine_customer;
            GRANT UPDATE ("StartOn", "ConfirmedStartOn", "EndOn", "DepartureReason", "ExistingSource", "OriginalVerifiedStartOn", "OriginalVerifiedSource") ON personnel.employment_periods TO umbrine_customer;
            GRANT SELECT, INSERT ON personnel.employment_corrections TO umbrine_customer;
            GRANT UPDATE ("Resolution", "ResolvedBy") ON personnel.employment_corrections TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON personnel.people, personnel.role_assignments TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON personnel.probation_presets, personnel.probation_cases TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON
                personnel.probation_preset_check_ins, personnel.probation_preset_stages,
                personnel.probation_case_check_ins, personnel.probation_case_stages TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON personnel.absences TO umbrine_customer;
            GRANT SELECT, INSERT ON personnel.workflow_notification_receipts TO umbrine_customer;
            GRANT UPDATE ("ReadAt", "EmailedAt", "EmailLeaseId", "EmailLeaseUntil") ON personnel.workflow_notification_receipts TO umbrine_customer;
            GRANT SELECT, INSERT ON personnel.affiliation_timelines, personnel.affiliations TO umbrine_customer;
            GRANT UPDATE ("Version") ON personnel.affiliation_timelines TO umbrine_customer;
            GRANT UPDATE ("DefinitionId", "EndsOn", "CancelledAt") ON personnel.affiliations TO umbrine_customer;
            GRANT SELECT, INSERT ON personnel.reporting_timelines, personnel.reporting_lines TO umbrine_customer;
            GRANT UPDATE ("Version") ON personnel.reporting_timelines TO umbrine_customer;
            GRANT UPDATE ("ManagerId", "EndsOn", "CancelledAt") ON personnel.reporting_lines TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON personnel.onboarding_presets, personnel.onboarding_cases TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON personnel.onboarding_activities, personnel.checklist_preset_activities TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON personnel.checklist_draft_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON personnel.technology_experience TO umbrine_customer;
            GRANT SELECT, INSERT ON personnel.history TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(token);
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
        await using var db = PersonnelDesignTimeFactory.Create(customerConnection.ConnectionString);
        return await TenantRls.VerifyAsync(db, customerConnection, cancellationToken);
    }
}

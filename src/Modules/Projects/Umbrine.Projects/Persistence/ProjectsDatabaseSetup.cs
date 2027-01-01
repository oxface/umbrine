using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.Projects.Persistence;

public static class ProjectsDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken cancellationToken
    )
    {
        await using var db = ProjectsDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(cancellationToken);
        await TenantRls.ApplyAsync(db, cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA projects TO umbrine_customer;
            GRANT SELECT, INSERT ON
                projects.customer_accounts, projects.projects, projects.articles, projects.history
                TO umbrine_customer;
            GRANT UPDATE (
                "Name", "ArticlesRevision", "TimeReportReviewerPersonId", "TimeReportSubstituteReviewerPersonId",
                "ManagerPersonId", "OvertimeApproverPersonId", "OwningDepartmentId", "OwnershipVersion",
                "TimeReportReviewerReadmissionId", "TimeReportSubstituteReviewerReadmissionId", "OvertimeApproverReadmissionId",
                "OvertimeApproverDesignationId", "TimeReportReviewerDesignationId", "Status", "EndedOn", "CancellationReason"
            ) ON projects.projects TO umbrine_customer;
            GRANT UPDATE ("Name", "OwningDepartmentId", "OwnershipVersion", "ClosedAt") ON projects.customer_accounts TO umbrine_customer;
            GRANT UPDATE ("Name") ON projects.articles TO umbrine_customer;
            GRANT SELECT, INSERT ON projects.assignments TO umbrine_customer;
            GRANT UPDATE ("Responsibility", "EndsOn") ON projects.assignments TO umbrine_customer;
            GRANT SELECT, INSERT ON projects.assignment_requests TO umbrine_customer;
            GRANT UPDATE ("Status", "ProjectId", "AssignmentId", "DecisionNote", "DecidedAt")
                ON projects.assignment_requests TO umbrine_customer;
            GRANT SELECT, INSERT ON projects.expert_requests, projects.expert_invitations TO umbrine_customer;
            GRANT SELECT, INSERT ON projects.expert_interests TO umbrine_customer;
            GRANT UPDATE ("Status") ON projects.expert_interests TO umbrine_customer;
            GRANT UPDATE ("IsCancelled", "OpportunityClosed", "Version") ON projects.expert_requests TO umbrine_customer;
            GRANT UPDATE ("Status", "AssignmentId", "RespondedAt") ON projects.expert_invitations TO umbrine_customer;
            GRANT SELECT, INSERT ON projects.teams TO umbrine_customer;
            GRANT UPDATE ("Name", "Version") ON projects.teams TO umbrine_customer;
            GRANT SELECT, INSERT, DELETE ON projects.team_members, projects.project_teams TO umbrine_customer;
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
        await using var db = ProjectsDesignTimeFactory.Create(customerConnection.ConnectionString);
        return await TenantRls.VerifyAsync(db, customerConnection, cancellationToken);
    }
}

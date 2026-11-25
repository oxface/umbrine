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
                "OvertimeApproverPersonId", "OwningDepartmentId", "OwnershipVersion"
            ) ON projects.projects TO umbrine_customer;
            GRANT UPDATE ("OwningDepartmentId", "OwnershipVersion") ON projects.customer_accounts TO umbrine_customer;
            GRANT UPDATE ("Name") ON projects.articles TO umbrine_customer;
            GRANT SELECT, INSERT ON projects.assignments TO umbrine_customer;
            GRANT UPDATE ("EndsOn") ON projects.assignments TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }
}

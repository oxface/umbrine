using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Npgsql;
using Umbrine.Growth.Persistence.Setup;
using Umbrine.Handbook.Persistence.Setup;
using Umbrine.Hiring.Persistence.Setup;
using Umbrine.Personnel.Persistence.Setup;
using Umbrine.Projects.Persistence;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.Migrator;

// A failed check throws, so the finite migrator exits with an error and the server does not start.
internal static class RowSecurityVerification
{
    internal static async Task RunAsync(
        string setup,
        string role,
        string password,
        CancellationToken cancellationToken
    )
    {
        var customer = new NpgsqlConnectionStringBuilder(setup)
        {
            Username = role,
            Password = password,
        };
        await using var connection = new NpgsqlConnection(customer.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        Report(
            "personnel",
            await PersonnelDatabaseSetup.VerifyRowSecurityAsync(connection, cancellationToken)
        );
        Report(
            "hiring",
            await HiringDatabaseSetup.VerifyRowSecurityAsync(connection, cancellationToken)
        );
        Report(
            "handbook",
            await HandbookDatabaseSetup.VerifyRowSecurityAsync(connection, cancellationToken)
        );
        Report(
            "growth",
            await GrowthDatabaseSetup.VerifyRowSecurityAsync(connection, cancellationToken)
        );
        Report(
            "projects",
            await ProjectsDatabaseSetup.VerifyRowSecurityAsync(connection, cancellationToken)
        );
        Report(
            "time_reporting",
            await TimeReportingDatabaseSetup.VerifyRowSecurityAsync(connection, cancellationToken)
        );
    }

    private static void Report(string module, IReadOnlyList<TenantRlsTable> tables) =>
        Console.WriteLine($"Row security verified for {tables.Count} tables in {module}.");
}

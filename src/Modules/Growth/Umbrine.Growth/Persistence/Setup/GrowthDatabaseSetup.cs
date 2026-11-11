using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.Growth.Persistence.Setup;

public static class GrowthDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken cancellationToken
    )
    {
        await using var db = GrowthDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA growth TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.skills, growth.target_profiles, growth.tags TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.skill_revisions, growth.skill_levels, growth.skill_points,
                growth.skill_tags, growth.target_profile_revisions, growth.target_profile_requirements TO umbrine_customer;
            GRANT SELECT, INSERT ON growth.history TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }
}

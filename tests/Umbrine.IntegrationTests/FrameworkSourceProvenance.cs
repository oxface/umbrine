using System.Text.Json;
using Npgsql;

namespace Umbrine.IntegrationTests;

/// <summary>Reads and seeds the server-only framework source provenance on stored revision rows.</summary>
internal static class FrameworkSourceProvenance
{
    internal static Task SetSkillSourceAsync(
        FoundationFixture fixture,
        Guid organization,
        Guid skillId,
        int number,
        string sourceText
    ) =>
        ExecuteAsync(
            fixture,
            """
            UPDATE growth.skill_revisions SET "SourceText" = @source
            WHERE "OrganizationId" = @organization AND "SkillId" = @owner AND "Number" = @number
            """,
            organization,
            skillId,
            number,
            sourceText
        );

    internal static Task SetProfileSourceAsync(
        FoundationFixture fixture,
        Guid organization,
        Guid profileId,
        int number,
        string sourceText
    ) =>
        ExecuteAsync(
            fixture,
            """
            UPDATE growth.target_profile_revisions SET "SourceText" = @source
            WHERE "OrganizationId" = @organization AND "ProfileId" = @owner AND "Number" = @number
            """,
            organization,
            profileId,
            number,
            sourceText
        );

    internal static Task<string?> SkillSourceAsync(
        FoundationFixture fixture,
        Guid organization,
        Guid skillId,
        int number
    ) =>
        ReadAsync(
            fixture,
            """
            SELECT "SourceText" FROM growth.skill_revisions
            WHERE "OrganizationId" = @organization AND "SkillId" = @owner AND "Number" = @number
            """,
            organization,
            skillId,
            number
        );

    internal static Task<string?> ProfileSourceAsync(
        FoundationFixture fixture,
        Guid organization,
        Guid profileId,
        int number
    ) =>
        ReadAsync(
            fixture,
            """
            SELECT "SourceText" FROM growth.target_profile_revisions
            WHERE "OrganizationId" = @organization AND "ProfileId" = @owner AND "Number" = @number
            """,
            organization,
            profileId,
            number
        );

    /// <summary>Asserts that no object at any depth of a serialized response names a source-text property.</summary>
    internal static void AssertNoSourceText(string json, string route)
    {
        using var document = JsonDocument.Parse(json);
        Assert.False(HasSourceText(document.RootElement), $"{route} returned sourceText.");
    }

    private static bool HasSourceText(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.Object => element
                .EnumerateObject()
                .Any(property =>
                    property.Name.Equals("sourceText", StringComparison.OrdinalIgnoreCase)
                    || HasSourceText(property.Value)
                ),
            JsonValueKind.Array => element.EnumerateArray().Any(HasSourceText),
            _ => false,
        };

    private static async Task ExecuteAsync(
        FoundationFixture fixture,
        string sql,
        Guid organization,
        Guid owner,
        int number,
        string sourceText
    )
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("organization", organization);
        command.Parameters.AddWithValue("owner", owner);
        command.Parameters.AddWithValue("number", number);
        command.Parameters.AddWithValue("source", sourceText);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
    }

    private static async Task<string?> ReadAsync(
        FoundationFixture fixture,
        string sql,
        Guid organization,
        Guid owner,
        int number
    )
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("organization", organization);
        command.Parameters.AddWithValue("owner", owner);
        command.Parameters.AddWithValue("number", number);
        return (string?)await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }
}

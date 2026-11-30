using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.Handbook.Persistence.Setup;

public static class HandbookDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken cancellationToken
    )
    {
        await using var db = HandbookDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA handbook TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON handbook.pages TO umbrine_customer;
            GRANT SELECT, INSERT ON handbook.history, handbook.draft_conversations TO umbrine_customer;
            GRANT UPDATE ("State", "Version") ON handbook.draft_conversations TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Exposes only an approved published page through the workforce runtime login.</summary>
    public static async Task ProvisionOperatorAsync(
        string setupConnectionString,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            CREATE OR REPLACE FUNCTION handbook.read_support_page(
                requested_organization uuid, requested_session uuid, staff_issuer text, staff_subject text
            ) RETURNS TABLE ("Title" text, "Section" text, "Markdown" text, "Version" bigint)
            LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog AS $body$
                SELECT page."PublishedTitle"::text, page."PublishedSection"::text,
                       page."PublishedMarkdown", page."PublishedVersion"
                FROM access.support_sessions AS session
                JOIN access.memberships AS member
                  ON member."OrganizationId" = session."OrganizationId"
                 AND member."UserId" = session."EffectiveUserId"
                JOIN access.memberships AS approver
                  ON approver."OrganizationId" = session."OrganizationId"
                 AND approver."UserId" = session."ApprovedBy"
                JOIN handbook.pages AS page
                  ON page."OrganizationId" = session."OrganizationId"
                 AND page."Slug" = session."PageSlug"
                WHERE session."OrganizationId" = requested_organization
                  AND session."Id" = requested_session
                  AND session."StaffIssuer" = staff_issuer
                  AND session."StaffSubject" = staff_subject
                  AND session."RevokedAt" IS NULL
                  AND session."ExpiresAt" > statement_timestamp()
                  AND member."IsActive"
                  AND (member."SuspensionAt" IS NULL OR member."SuspensionAt" > statement_timestamp())
                  AND member."ReadmissionId" IS NOT DISTINCT FROM session."EffectiveReadmissionId"
                  AND approver."IsActive"
                  AND (approver."SuspensionAt" IS NULL OR approver."SuspensionAt" > statement_timestamp())
                  AND approver."ReadmissionId" IS NOT DISTINCT FROM session."ApproverReadmissionId"
                  AND page."PublishedVersion" = session."PublishedVersion"
                  AND NOT EXISTS (
                      SELECT 1 FROM access.organization_availability AS availability
                      WHERE availability."OrganizationId" = requested_organization AND NOT availability."IsActive"
                  );
            $body$;
            REVOKE ALL ON FUNCTION handbook.read_support_page(uuid, uuid, text, text) FROM PUBLIC;
            GRANT USAGE ON SCHEMA handbook TO umbrine_operator;
            GRANT EXECUTE ON FUNCTION handbook.read_support_page(uuid, uuid, text, text) TO umbrine_operator;
            """,
            connection
        );
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

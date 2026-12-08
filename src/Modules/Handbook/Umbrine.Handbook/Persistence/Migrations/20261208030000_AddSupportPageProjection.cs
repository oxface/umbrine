using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Umbrine.Handbook.Persistence.Migrations;

[DbContext(typeof(HandbookDbContext))]
[Migration("20261208030000_AddSupportPageProjection")]
public sealed class AddSupportPageProjection : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION handbook.read_support_page(
                requested_organization uuid, requested_session uuid, staff_issuer text, staff_subject text
            ) RETURNS TABLE ("Title" text, "Section" text, "Markdown" text, "Version" bigint)
            LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $body$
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
            """
        );

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP FUNCTION handbook.read_support_page(uuid, uuid, text, text);");
}

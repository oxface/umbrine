using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Umbrine.Access.Persistence.Migrations;

[DbContext(typeof(AccessDbContext))]
[Migration("20261205223746_InvitationDeliveryReadmissionCheck")]
public sealed class InvitationDeliveryReadmissionCheck : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        // Match the committed-readmission branch of acceptance's membership check, not suspension.
        migrationBuilder.Sql(
            """
            CREATE FUNCTION access.invitation_superseded_by_readmission(requested_organization uuid, requested_invitation uuid)
            RETURNS boolean
            LANGUAGE sql STABLE STRICT SECURITY DEFINER SET search_path = pg_catalog, pg_temp
            RETURN EXISTS (
                SELECT 1
                FROM access.invitations AS pending
                JOIN access.invitations AS accepted
                  ON accepted."OrganizationId" = pending."OrganizationId"
                 AND accepted."NormalizedEmail" = pending."NormalizedEmail"
                JOIN access.memberships AS member
                  ON member."OrganizationId" = accepted."OrganizationId"
                 AND member."UserId" = accepted."AcceptedBy"
                WHERE pending."OrganizationId" = requested_organization
                  AND pending."Id" = requested_invitation
                  AND pending."AcceptedBy" IS NULL
                  AND NOT pending."IsRevoked"
                  AND member."ReadmittedAt" >= pending."CreatedAt"
            );
            REVOKE ALL ON FUNCTION access.invitation_superseded_by_readmission(uuid, uuid) FROM PUBLIC;
            """
        );

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP FUNCTION access.invitation_superseded_by_readmission(uuid, uuid);");
}
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations;

public partial class ReviewAssessmentNotifications : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            ALTER TABLE growth.review_preparation_receipts
                DROP CONSTRAINT "PK_review_preparation_receipts";
            ALTER TABLE growth.review_preparation_receipts RENAME TO review_notification_receipts;
            ALTER TABLE growth.review_notification_receipts RENAME COLUMN "PersonId" TO "SubjectId";
            ALTER TABLE growth.review_notification_receipts RENAME COLUMN "TargetOn" TO "Occurrence";
            ALTER TABLE growth.review_notification_receipts
                ALTER COLUMN "Occurrence" TYPE varchar(32) USING to_char("Occurrence", 'YYYYMMDD'),
                ADD COLUMN "Kind" varchar(32) NOT NULL DEFAULT 'review-preparation';
            ALTER TABLE growth.review_notification_receipts
                ALTER COLUMN "Kind" DROP DEFAULT,
                ADD CONSTRAINT "PK_review_notification_receipts"
                    PRIMARY KEY ("OrganizationId", "RecipientId", "Kind", "SubjectId", "Occurrence");
            """
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DELETE FROM growth.review_notification_receipts WHERE "Kind" <> 'review-preparation';
            ALTER TABLE growth.review_notification_receipts
                DROP CONSTRAINT "PK_review_notification_receipts",
                DROP COLUMN "Kind",
                ALTER COLUMN "Occurrence" TYPE date USING to_date("Occurrence", 'YYYYMMDD');
            ALTER TABLE growth.review_notification_receipts RENAME COLUMN "SubjectId" TO "PersonId";
            ALTER TABLE growth.review_notification_receipts RENAME COLUMN "Occurrence" TO "TargetOn";
            ALTER TABLE growth.review_notification_receipts RENAME TO review_preparation_receipts;
            ALTER TABLE growth.review_preparation_receipts
                ADD CONSTRAINT "PK_review_preparation_receipts"
                    PRIMARY KEY ("OrganizationId", "RecipientId", "PersonId", "TargetOn");
            """
        );
    }
}

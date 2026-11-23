using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations;

public partial class CalendarHolidayDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            ALTER TABLE access.organizations
                RENAME COLUMN "Holidays" TO "HolidayDates";
            ALTER TABLE access.organizations
                ADD COLUMN "Holidays" jsonb NOT NULL DEFAULT '[]'::jsonb;

            UPDATE access.organizations
            SET "Holidays" = (
                SELECT COALESCE(jsonb_agg(jsonb_build_object('Date', holiday) ORDER BY holiday), '[]'::jsonb)
                FROM unnest("HolidayDates") AS holiday
            );

            ALTER TABLE access.organizations DROP COLUMN "HolidayDates";
            """
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            ALTER TABLE access.organizations
                RENAME COLUMN "Holidays" TO "HolidayDetails";
            ALTER TABLE access.organizations
                ADD COLUMN "Holidays" date[] NOT NULL DEFAULT ARRAY[]::date[];

            UPDATE access.organizations
            SET "Holidays" = ARRAY(
                SELECT (holiday->>'Date')::date
                FROM jsonb_array_elements("HolidayDetails") AS holiday
                ORDER BY holiday->>'Date'
            );

            ALTER TABLE access.organizations DROP COLUMN "HolidayDetails";
            """
        );
    }
}

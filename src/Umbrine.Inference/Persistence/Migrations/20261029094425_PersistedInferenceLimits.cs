using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Inference.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersistedInferenceLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "limits",
                schema: "inference",
                columns: table => new
                {
                    Scope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MonthlyCalls = table.Column<int>(type: "integer", nullable: false),
                    MonthlyTokens = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_limits", x => x.Scope);
                    table.CheckConstraint("CK_limits_nonnegative", "\"MonthlyCalls\" >= 0 AND \"MonthlyTokens\" >= 0");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "limits",
                schema: "inference");
        }
    }
}

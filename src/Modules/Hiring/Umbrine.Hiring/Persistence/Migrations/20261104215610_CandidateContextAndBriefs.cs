using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CandidateContextAndBriefs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "candidates",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    ExternalReference = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidates", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "considerations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CandidateId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CvText = table.Column<string>(type: "character varying(250000)", maxLength: 250000, nullable: false),
                    ScreeningNotes = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    BriefSummary = table.Column<string>(type: "character varying(32000)", maxLength: 32000, nullable: false),
                    BriefSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_considerations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_considerations_candidates_OrganizationId_CandidateId",
                        columns: x => new { x.OrganizationId, x.CandidateId },
                        principalSchema: "hiring",
                        principalTable: "candidates",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_considerations_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "candidate_brief_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_brief_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_candidate_brief_conversations_considerations_OrganizationId~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "candidate_brief_findings",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Evidence = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ToVerify = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SourceKeys = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_brief_findings", x => new { x.OrganizationId, x.ConsiderationId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_candidate_brief_findings_considerations_OrganizationId_Cons~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_candidate_brief_conversations_OrganizationId_ConsiderationI~",
                schema: "hiring",
                table: "candidate_brief_conversations",
                columns: new[] { "OrganizationId", "ConsiderationId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_candidates_OrganizationId_Slug",
                schema: "hiring",
                table: "candidates",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_considerations_OrganizationId_CandidateId_OpeningId",
                schema: "hiring",
                table: "considerations",
                columns: new[] { "OrganizationId", "CandidateId", "OpeningId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_considerations_OrganizationId_OpeningId",
                schema: "hiring",
                table: "considerations",
                columns: new[] { "OrganizationId", "OpeningId" });

            migrationBuilder.CreateIndex(
                name: "IX_considerations_OrganizationId_Slug",
                schema: "hiring",
                table: "considerations",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "candidate_brief_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "candidate_brief_findings",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "considerations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "candidates",
                schema: "hiring");
        }
    }
}
